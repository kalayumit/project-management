using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

public record Workflow(Guid Id,string[] Edges,string[] Reasons,int Revision);
public record AuditEvent(Guid Id,Guid TeamId,Guid Actor,DateTimeOffset At,string Action,Guid Target,string Detail);
public record Rights(bool CanComment,bool CanLog,bool CanComplete,bool CanDelivery);
public record Preference(Guid Id,string? Email,bool Assignment,bool Mention,bool Reminder,int Days,DateTimeOffset Since);
public record Receipt(string Id,DateTimeOffset At);

[DbContext(typeof(WorkDb))]
[Migration("20261225000900_Governance")]
public sealed class Governance : Migration
{
    protected override void Up(MigrationBuilder m)=>m.Sql("""
        ALTER TABLE "Members" ADD "CanComment" boolean NOT NULL DEFAULT true,
          ADD "CanLog" boolean NOT NULL DEFAULT true, ADD "CanComplete" boolean NOT NULL DEFAULT true,
          ADD "CanDelivery" boolean NOT NULL DEFAULT false;
        CREATE TABLE "Workflows" ("Id" uuid PRIMARY KEY REFERENCES "Teams","Edges" text[] NOT NULL,
          "Reasons" text[] NOT NULL,"Revision" integer NOT NULL);
        CREATE TABLE "AuditEvents" ("Id" uuid PRIMARY KEY,"TeamId" uuid NOT NULL REFERENCES "Teams",
          "Actor" uuid NOT NULL,"At" timestamptz NOT NULL,"Action" text NOT NULL,"Target" uuid NOT NULL,"Detail" text NOT NULL);
        CREATE INDEX ON "AuditEvents" ("TeamId","At");
        CREATE TABLE "Preferences" ("Id" uuid PRIMARY KEY REFERENCES "Members","Email" text,
          "Assignment" boolean NOT NULL,"Mention" boolean NOT NULL,"Reminder" boolean NOT NULL,
          "Days" integer NOT NULL,"Since" timestamptz NOT NULL);
        CREATE TABLE "Receipts" ("Id" text PRIMARY KEY,"At" timestamptz NOT NULL);
        """);
    protected override void Down(MigrationBuilder m)=>m.Sql("""
        DROP TABLE "Workflows","AuditEvents","Preferences","Receipts";
        ALTER TABLE "Members" DROP "CanComment", DROP "CanLog", DROP "CanComplete", DROP "CanDelivery";
        """);
}

public static partial class WorkApi
{
    static void Audit(WorkDb db, Member actor, string action, Guid target, string detail) =>
        db.AuditEvents.Add(new AuditEvent(Guid.NewGuid(),actor.TeamId,actor.Id,DateTimeOffset.UtcNow,action,target,detail));

    static bool Connected(Workflow flow)
    {
        string[] stages=["Backlog","To Do","In Progress","In Review","Testing","Done"];
        if(flow.Edges==null || flow.Reasons==null || flow.Edges.Length>30 ||
           flow.Edges.Distinct().Count()!=flow.Edges.Length || flow.Reasons.Except(flow.Edges).Any()) return false;
        var valid=stages.SelectMany(a=>stages.Where(b=>a!=b).Select(b=>a+">"+b));
        if(flow.Edges.Except(valid).Any())return false;
        var reachable=new HashSet<string>{"Backlog"};
        var finish=new HashSet<string>{"Done"};
        for(var i=0;i<stages.Length;i++)
            foreach(var edge in flow.Edges){
                var pair=edge.Split('>');
                if(pair[0]!="Done" && reachable.Contains(pair[0]))reachable.Add(pair[1]);
                if(finish.Contains(pair[1]))finish.Add(pair[0]);
            }
        return reachable.Count==6 && finish.Count==6;
    }

    static void GovernanceRoutes(RouteGroupBuilder api)
    {
        api.MapPost("/preferences",async Task<IResult>(Preference input, WorkDb db, HttpContext ctx, IConfiguration config)=>{
            var me=Mine(ctx).SingleOrDefault(m=>m.Id==input.Id);
            if(me==null)return Results.NotFound();
            var email=ctx.User.FindFirst("email")?.Value;
            var enabled=input.Assignment || input.Mention || input.Reminder;
            if(input.Days is <0 or >14)return Results.BadRequest();
            if(enabled && (string.IsNullOrWhiteSpace(config["Mail:Host"]) ||
                !string.Equals(ctx.User.FindFirst("email_verified")?.Value,"true",StringComparison.OrdinalIgnoreCase) ||
                !System.Net.Mail.MailAddress.TryCreate(email,out _)))return Results.BadRequest();
            var old=await db.Preferences.FindAsync(me.Id);
            var saved=input with {Email=enabled?email:null,Since=DateTimeOffset.UtcNow};
            if(old==null)db.Preferences.Add(saved);
            else db.Entry(old).CurrentValues.SetValues(saved);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
        api.MapGet("/audit/{id:guid}",async Task<IResult>(Guid id,WorkDb db,HttpContext ctx)=>{
            if(!Mine(ctx).Any(m=>m.TeamId==id && m.Role=="Admin"))return Results.NotFound();
            return Results.Ok(await db.AuditEvents.Where(a=>a.TeamId==id).OrderByDescending(a=>a.At).Take(200).ToListAsync());
        });
        api.MapPost("/workflow",async Task<IResult>(Workflow flow,WorkDb db,HttpContext ctx)=>{
            var actor=Mine(ctx).SingleOrDefault(m=>m.TeamId==flow.Id && Lead(m));
            if(actor==null)return Results.StatusCode(403);
            if(!Connected(flow))return Results.BadRequest("Every stage must be reachable from Backlog and lead to Done.");
            await using var tx=await db.Database.BeginTransactionAsync();
            await LockTeam(db,flow.Id);
            actor=await CurrentActor(db,ctx,flow.Id);
            if(actor==null||!Lead(actor))return Results.StatusCode(403);
            var old=await db.Workflows.FindAsync(flow.Id);
            if((old?.Revision??0)!=flow.Revision)return Results.Conflict();
            var next=flow with {Revision=flow.Revision+1};
            if(old==null)db.Workflows.Add(next);
            else db.Entry(old).CurrentValues.SetValues(next);
            Audit(db,actor,"Workflow published",flow.Id,$"Revision {next.Revision}. "+string.Join(", ",next.Edges.Select(e=>e+(next.Reasons.Contains(e)?" (reason)":""))));
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Results.Ok(next);
        });
        api.MapPost("/members/{id:guid}/rights",async Task<IResult>(Guid id,Rights r,WorkDb db,HttpContext ctx)=>{
            var member=await db.Members.FindAsync(id);
            var admin=Mine(ctx).SingleOrDefault(m=>m.TeamId==member?.TeamId && m.Role=="Admin");
            if(member==null||admin==null)return Results.NotFound();
            await using var tx=await db.Database.BeginTransactionAsync();
            await LockTeam(db,member.TeamId);
            admin=await CurrentActor(db,ctx,member.TeamId);
            if(admin==null||admin.Role!="Admin")return Results.NotFound();
            await db.Entry(member).ReloadAsync();
            if(db.Entry(member).State==EntityState.Detached)return Results.NotFound();
            if(member.Role is "Admin" or "Viewer")return Results.StatusCode(403);
            db.Entry(member).CurrentValues.SetValues(r);
            Audit(db,admin,"Permissions changed",id,$"Comments {r.CanComment}, time {r.CanLog}, completion {r.CanComplete}, delegated delivery {r.CanDelivery}");
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Results.NoContent();
        });
    }
}
