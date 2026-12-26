using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using System.Text.Json;

public record FieldSpec(Guid Id, Guid TeamId, string Name, string Kind);
public record Rules(Guid Id, bool UrgentBlocked, bool HighBugs, bool RequireChecklist=false, bool ResetChecklist=false, bool ReleaseApproval=false);

[DbContext(typeof(WorkDb))]
[Migration("20261227000200_ChecklistRules")]
public sealed class ChecklistRulesMigration : Migration
{
    protected override void Up(MigrationBuilder m)=>m.Sql("""
        ALTER TABLE "Rules" ADD "RequireChecklist" boolean NOT NULL DEFAULT false,
                            ADD "ResetChecklist" boolean NOT NULL DEFAULT false;
        """);
    protected override void Down(MigrationBuilder m)=>m.Sql("""
        ALTER TABLE "Rules" DROP COLUMN "RequireChecklist", DROP COLUMN "ResetChecklist";
        """);
}
public record PersonalView(Guid Id, string Issuer, string Subject, string Name, string Filters);

[DbContext(typeof(WorkDb))]
[Migration("20261225000700_Extensions")]
public sealed class Extensions : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        ALTER TABLE "Tickets" ADD "Requires" uuid[], ADD "RepeatDays" integer,
          ADD "Extras" text, ADD "PreviousId" uuid UNIQUE REFERENCES "Tickets";
        CREATE TABLE "Fields" ("Id" uuid PRIMARY KEY, "TeamId" uuid NOT NULL REFERENCES "Teams",
          "Name" text NOT NULL, "Kind" text NOT NULL, UNIQUE ("TeamId","Name"));
        CREATE TABLE "Rules" ("Id" uuid PRIMARY KEY REFERENCES "Teams",
          "UrgentBlocked" boolean NOT NULL,"HighBugs" boolean NOT NULL);
        CREATE TABLE "Views" ("Id" uuid PRIMARY KEY,"Issuer" text NOT NULL,
          "Subject" text NOT NULL,"Name" text NOT NULL,"Filters" text NOT NULL,
          UNIQUE ("Issuer","Subject","Name"));
        """);
    protected override void Down(MigrationBuilder m) => m.Sql("""
        DROP TABLE "Fields","Rules","Views";
        ALTER TABLE "Tickets" DROP "Requires", DROP "RepeatDays", DROP "Extras", DROP "PreviousId";
        """);
}

public static partial class WorkApi
{
    static void MapExtensions(RouteGroupBuilder api)
    {
        api.MapPost("/fields", async Task<IResult> (FieldSpec field, WorkDb db, HttpContext ctx) =>
        {
            if (!Mine(ctx).Any(m=>m.TeamId==field.TeamId && Lead(m))) return Results.StatusCode(403);
            if (string.IsNullOrWhiteSpace(field.Name) || field.Name.Length>60 ||
                field.Kind is not ("Text" or "Number" or "Date")) return Results.BadRequest();
            var result = field with { Id=Guid.NewGuid(), Name=field.Name.Trim() };
            if (await db.Fields.AnyAsync(x=>x.TeamId==field.TeamId && x.Name==result.Name)) return Results.Conflict();
            db.Fields.Add(result);
            Audit(db,Mine(ctx).Single(m=>m.TeamId==field.TeamId),"Field added",result.Id,result.Name+" · "+result.Kind);
            await db.SaveChangesAsync();
            return Results.Ok(result);
        });
        api.MapPost("/rules", async Task<IResult> (Rules r, WorkDb db, HttpContext ctx) =>
        {
            if (!Mine(ctx).Any(m=>m.TeamId==r.Id && Lead(m))) return Results.StatusCode(403);
            await using var tx=await db.Database.BeginTransactionAsync();
            await LockTeam(db,r.Id);
            var actor=await CurrentActor(db,ctx,r.Id);
            if(actor==null||!Lead(actor))return Results.StatusCode(403);
            var existing=await db.Rules.FindAsync(r.Id);
            if((existing?.ReleaseApproval??false)!=r.ReleaseApproval &&
                actor.Role!="Admin")return Results.StatusCode(403);
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "Rules" ("Id","UrgentBlocked","HighBugs","RequireChecklist","ResetChecklist","ReleaseApproval") VALUES ({r.Id},{r.UrgentBlocked},{r.HighBugs},{r.RequireChecklist},{r.ResetChecklist},{r.ReleaseApproval})
                ON CONFLICT ("Id") DO UPDATE SET "UrgentBlocked"=EXCLUDED."UrgentBlocked","HighBugs"=EXCLUDED."HighBugs",
                "RequireChecklist"=EXCLUDED."RequireChecklist","ResetChecklist"=EXCLUDED."ResetChecklist","ReleaseApproval"=EXCLUDED."ReleaseApproval"
                """);
            Audit(db,actor,"Rules changed",r.Id,
                $"Urgent blocked {r.UrgentBlocked}, high bugs {r.HighBugs}, require checklist {r.RequireChecklist}, reset checklist {r.ResetChecklist}, release approval {r.ReleaseApproval}");
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Results.NoContent();
        });
        api.MapPost("/views", async Task<IResult> (PersonalView v, WorkDb db, HttpContext ctx) =>
        {
            var me=Mine(ctx)[0];
            if (string.IsNullOrWhiteSpace(v.Name) || v.Name.Length>80 ||
                string.IsNullOrEmpty(v.Filters) || v.Filters.Length>5000) return Results.BadRequest();
            try { if (JsonSerializer.Deserialize<Dictionary<string,JsonElement>>(v.Filters)==null) return Results.BadRequest(); }
            catch (JsonException) { return Results.BadRequest(); }
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "Views" VALUES ({Guid.NewGuid()},{me.Issuer},{me.Subject},{v.Name.Trim()},{v.Filters})
                ON CONFLICT ("Issuer","Subject","Name") DO UPDATE SET "Filters"=EXCLUDED."Filters"
                """);
            return Results.NoContent();
        });
        api.MapPost("/views/{id:guid}/remove", async Task<IResult> (Guid id, WorkDb db, HttpContext ctx) =>
        {
            var me=Mine(ctx)[0];
            var count=await db.Views.Where(v=>v.Id==id && v.Issuer==me.Issuer && v.Subject==me.Subject).ExecuteDeleteAsync();
            return count==1 ? Results.NoContent() : Results.NotFound();
        });
    }

    static async Task<bool> CheckLinks(WorkDb db, Ticket t, Ticket? old, Member actor)
    {
        var links=t.Requires??[];
        if (!Lead(actor) && (t.RepeatDays!=old?.RepeatDays || !links.SequenceEqual(old?.Requires??[]))) return false;
        if (links.Length>50 || links.Distinct().Count()!=links.Length) return false;
        if (t.RepeatDays is int days && (days<1 || days>365 || t.Due==null ||
            t.Due>DateOnly.MaxValue.AddDays(-days))) return false;
        if (t.Extras!=null)
        {
            if (t.Extras.Length>16000) return false;
            Dictionary<string,string>? values;
            try { values=JsonSerializer.Deserialize<Dictionary<string,string>>(t.Extras); }
            catch(JsonException) {return false;}
            if (values==null) return false;
            var fields=await db.Fields.Where(x=>x.TeamId==t.TeamId).ToListAsync();
            foreach(var (key,value) in values)
            {
                var spec=fields.Find(x=>x.Id.ToString()==key);
                if (spec==null || value==null || value.Length>500) return false;
                if (spec.Kind=="Date" && !DateOnly.TryParseExact(value,"yyyy-MM-dd",out _)) return false;
                if (spec.Kind=="Number" && !decimal.TryParse(value,System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture,out _)) return false;
            }
        }
        if (links.Length==0 && old?.Status!="Done") return true;
        var team=await db.Tickets.Where(x=>x.TeamId==t.TeamId)
            .Select(x=>new { x.Id,x.Requires,x.Status }).ToDictionaryAsync(x=>x.Id);
        if (old?.Status=="Done" && t.Status!="Done" && team.Values.Any(x=>
            x.Status=="Done" && (x.Requires??[]).Contains(t.Id))) return false;
        var visited=new HashSet<Guid>();
        var todo=new Stack<Guid>(links);
        while(todo.TryPop(out var id))
        {
            if (!visited.Add(id)) continue;
            if (id==t.Id || !team.TryGetValue(id,out var p) || (t.Status=="Done" && p.Status!="Done")) return false;
            foreach(var parent in p.Requires??[]) todo.Push(parent);
        }
        return true;
    }

    static async Task SpawnNext(WorkDb db, Ticket t, Member actor)
    {
        if (t.Status!="Done" || t.RepeatDays is not int days ||
            await db.Tickets.AnyAsync(x=>x.PreviousId==t.Id)) return;
        var next=t with { Id=Guid.NewGuid(), PreviousId=t.Id, Status="Backlog", Revision=1,
            Due=t.Due?.AddDays(days), StartDate=t.StartDate?.AddDays(days), SprintId=null,
            ReleaseId=null, MilestoneId=null, ParentId=null, Requires=null, Reason=null, Blocker=null, BlockedAt=null };
        if((await db.Rules.FindAsync(t.TeamId))?.ResetChecklist==true)
            next=next with { Description=System.Text.RegularExpressions.Regex.Replace(t.Description,
                @"(?m)^([ \t]*- )\[[xX]\](?=[ \t]+\S)","$1[ ]") };
        db.Tickets.Add(next);
        await db.SaveChangesAsync();
        db.Changes.Add(new Change(Guid.NewGuid(),next.Id,actor.Id,DateTimeOffset.UtcNow,1,
            JsonSerializer.Serialize(next,JsonSerializerOptions.Web)));
        if(next.Assignee is Guid owner)
            db.Alerts.Add(new Alert(Guid.NewGuid(),owner,next.Id,"Assigned",DateTimeOffset.UtcNow,false));
        await db.SaveChangesAsync();
    }
}
