using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using System.Text.Json;

public record SprintClose(Guid Id, DateTimeOffset At, int Completed);
public record Delivery(Guid Id, Guid TeamId, Guid AreaId, string Kind, string Name,
    string State, string Severity, Guid? Owner, DateOnly? Target, string Notes, int Revision,
    Guid? ReadyBy=null, Guid? ApprovedBy=null, bool ReviewRequired=false, string? ReadinessChecklist=null);

[DbContext(typeof(WorkDb))]
[Migration("20261227000300_ReleaseApproval")]
public sealed class ReleaseApprovalMigration : Migration
{
    protected override void Up(MigrationBuilder m)=>m.Sql("""
        ALTER TABLE "Rules" ADD "ReleaseApproval" boolean NOT NULL DEFAULT false;
        ALTER TABLE "Deliveries" ADD "ReadyBy" uuid, ADD "ApprovedBy" uuid,
            ADD "ReviewRequired" boolean NOT NULL DEFAULT false;
        """);
    protected override void Down(MigrationBuilder m)=>m.Sql("""
        ALTER TABLE "Deliveries" DROP COLUMN "ReadyBy", DROP COLUMN "ApprovedBy", DROP COLUMN "ReviewRequired";
        ALTER TABLE "Rules" DROP COLUMN "ReleaseApproval";
        """);
}
[DbContext(typeof(WorkDb))]
[Migration("20261227000900_ReleaseReadinessChecklist")]
public sealed class ReleaseReadinessChecklistMigration : Migration
{
    protected override void Up(MigrationBuilder m)=>m.Sql("""
        ALTER TABLE "Deliveries" ADD "ReadinessChecklist" text;
        """);
    protected override void Down(MigrationBuilder m)=>m.Sql("""
        ALTER TABLE "Deliveries" DROP COLUMN "ReadinessChecklist";
        """);
}
public record ReleaseCheck(string Label, bool Required, bool Complete, string? Evidence, Guid? CompletedBy=null, DateTimeOffset? CompletedAt=null, Guid? Id=null);
public record CodeLink(Guid Id, Guid TicketId, string Url, string Title, string State, DateTimeOffset At);

[DbContext(typeof(WorkDb))]
[Migration("20261225000800_Delivery")]
public sealed class DeliveryMigration : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        CREATE TABLE "SprintCloses" ("Id" uuid PRIMARY KEY REFERENCES "Plans",
          "At" timestamptz, "Completed" integer NOT NULL);
        CREATE TABLE "Deliveries" ("Id" uuid PRIMARY KEY, "TeamId" uuid NOT NULL REFERENCES "Teams",
          "AreaId" uuid NOT NULL REFERENCES "Areas", "Kind" text NOT NULL, "Name" text NOT NULL,
          "State" text NOT NULL, "Severity" text NOT NULL, "Owner" uuid REFERENCES "Members",
          "Target" date, "Notes" text NOT NULL, "Revision" integer NOT NULL);
        CREATE UNIQUE INDEX release_version ON "Deliveries" ("TeamId","AreaId",lower("Name")) WHERE "Kind"='Release';
        ALTER TABLE "Tickets" ADD "ReleaseId" uuid REFERENCES "Deliveries";
        CREATE TABLE "CodeLinks" ("Id" uuid PRIMARY KEY, "TicketId" uuid NOT NULL REFERENCES "Tickets",
          "Url" text NOT NULL, "Title" text NOT NULL, "State" text NOT NULL, "At" timestamptz NOT NULL,
          UNIQUE ("TicketId","Url"));
        """);
    protected override void Down(MigrationBuilder m) => m.Sql("""
        ALTER TABLE "Tickets" DROP "ReleaseId";
        DROP TABLE "Deliveries","CodeLinks","SprintCloses";
        """);
}

public static partial class WorkApi
{
    static async Task<IResult> SaveDelivery(Delivery d, WorkDb db, HttpContext ctx)
    {
        if (!Mine(ctx).Any(m=>m.TeamId==d.TeamId && (Lead(m) || (m.Role=="Member" && m.CanDelivery)))) return Results.StatusCode(403);
        if (d.Kind is not ("Release" or "Risk" or "Issue") || string.IsNullOrWhiteSpace(d.Name) ||
            d.Name.Length>100 || d.Notes==null || d.Notes.Length>4000 ||
            d.Severity is not ("Low" or "Medium" or "High" or "Critical")) return Results.BadRequest();
        var release=d.Kind=="Release";
        ReleaseCheck[] checks=[];
        if(d.ReadinessChecklist!=null){
            if(!release || d.ReadinessChecklist.Length>16000)return Results.BadRequest();
            try { checks=JsonSerializer.Deserialize<ReleaseCheck[]>(d.ReadinessChecklist,JsonSerializerOptions.Web)??[]; }
            catch(JsonException){return Results.BadRequest();}
            if(checks.Length>40 || checks.Any(x=>x==null || string.IsNullOrWhiteSpace(x.Label) ||
                x.Label.Length>200 || x.Evidence?.Length>1000))return Results.BadRequest();
        }
        if(release && d.State=="Released" && checks.Any(x=>x.Required&&!x.Complete))return Results.Conflict();

        if (release ? d.State is not ("Planned" or "Ready" or "Released") :
            d.State is not ("Open" or "In progress" or "Resolved")) return Results.BadRequest();
        await using var tx=await db.Database.BeginTransactionAsync();
        await LockTeam(db,d.TeamId);
        var actor=await CurrentActor(db,ctx,d.TeamId);
        if(actor==null||!(Lead(actor)||(actor.Role=="Member"&&actor.CanDelivery)))return Results.StatusCode(403);
        var area=await db.Areas.FindAsync(d.AreaId);
        if (area==null || !area.Teams.Contains(d.TeamId)) return Results.NotFound();
        if (area.Archived || await db.Areas.AnyAsync(a=>a.Id==area.ProductId && a.Archived)) return Results.Conflict();
        if (d.Owner is Guid owner && !await db.Members.AnyAsync(m=>m.Id==owner && m.Active &&
            m.TeamId==d.TeamId && m.Role!="Viewer")) return Results.BadRequest();
        var old=await db.Deliveries.FindAsync(d.Id);
        if (d.Id!=Guid.Empty && (old==null || old.TeamId!=d.TeamId || old.AreaId!=d.AreaId || old.Kind!=d.Kind))
            return Results.NotFound();
        if ((old?.Revision??0)!=d.Revision || old?.State=="Released") return Results.Conflict();
        if(release){
            var previous=JsonSerializer.Deserialize<ReleaseCheck[]>(old?.ReadinessChecklist??"[]",JsonSerializerOptions.Web)??[];
            if(!Lead(actor) && !previous.Select(x=>(x.Id,x.Label,x.Required)).SequenceEqual(checks.Select(x=>(x.Id,x.Label,x.Required))))
                return Results.StatusCode(403);
            if(d.State=="Released" && old?.ReadinessChecklist!=d.ReadinessChecklist)
                return Results.Conflict();
            if(d.State!="Released" && d.ReadinessChecklist!=null){
                if(checks.Where(x=>x.Id.HasValue).GroupBy(x=>x.Id).Any(g=>g.Count()>1))
                    return Results.BadRequest();
                var now=DateTimeOffset.UtcNow;
                checks=checks.Select((x,i)=>{
                    var p=x.Id.HasValue?previous.FirstOrDefault(y=>y.Id==x.Id):
                        i<previous.Length && previous[i].Id==null?previous[i]:null;
                    var unchanged=p!=null && p.Label==x.Label && p.Required==x.Required &&
                        p.Complete && p.Evidence==x.Evidence && p.CompletedBy!=null && p.CompletedAt!=null;
                    return x with {Id=p?.Id??Guid.NewGuid(), CompletedBy=x.Complete?(unchanged?p!.CompletedBy:actor.Id):null,
                        CompletedAt=x.Complete?(unchanged?p!.CompletedAt:now):null};
                }).ToArray();
                d=d with {ReadinessChecklist=JsonSerializer.Serialize(checks,JsonSerializerOptions.Web)};
            }

        }
        var name=d.Name.Trim();
        if (release && await db.Deliveries.AnyAsync(x=>x.Id!=d.Id && x.TeamId==d.TeamId &&
            x.AreaId==d.AreaId && x.Kind=="Release" && x.Name.ToLower()==name.ToLower())) return Results.Conflict();
        if (d.State=="Released" && (old?.State!="Ready" ||
            await db.Tickets.AnyAsync(t=>t.ReleaseId==d.Id && (t.Status!="Done" ||
                (t.Blocker!=null && t.Blocker.Trim()!=""))))) return Results.Conflict();
        if(release && d.State=="Released"){
            var links=await db.Tickets.Where(t=>t.ReleaseId==d.Id).Select(t=>t.Requires).ToListAsync();
            var prerequisites=links.SelectMany(ids=>ids??[]).Distinct().ToArray();
            if(prerequisites.Length>0 && await db.Tickets.CountAsync(t=>prerequisites.Contains(t.Id) &&
                t.TeamId==d.TeamId && t.Status=="Done" && (t.Blocker==null || t.Blocker.Trim()==""))!=prerequisites.Length)
                return Results.Conflict();
        }
        var review=release && ((await db.Rules.FindAsync(d.TeamId))?.ReleaseApproval==true ||
            old?.ReviewRequired==true);
        if(review && d.State=="Released"){
            if(!Lead(actor)||old!.ReadyBy==actor.Id)return Results.StatusCode(403);
            if(old.ReadyBy==null || old.Name!=name || old.Owner!=d.Owner || old.Target!=d.Target ||
                old.Notes!=d.Notes || old.Severity!=d.Severity || old.ReadinessChecklist!=d.ReadinessChecklist)return Results.Conflict();
        }
        var saved=d with {
            ReadyBy=d.State=="Ready"?actor.Id:d.State=="Released"?old?.ReadyBy:null,
            ApprovedBy=review&&d.State=="Released"?actor.Id:null,
            ReviewRequired=review&&d.State!="Planned",
            Id=old?.Id??Guid.NewGuid(), Name=name, Revision=d.Revision+1 };
        var beforeChecks=JsonSerializer.Deserialize<ReleaseCheck[]>(old?.ReadinessChecklist??"[]",JsonSerializerOptions.Web)??[];
        var checklistChanged=old?.ReadinessChecklist!=saved.ReadinessChecklist;
        if(old==null)db.Deliveries.Add(saved);
        else db.Entry(old).CurrentValues.SetValues(saved);
        Audit(db,actor,saved.ApprovedBy.HasValue?"Release approved":"Delivery saved",saved.Id,saved.Kind+" · "+saved.State);
        if(release && checklistChanged)
            Audit(db,actor,"Release checklist updated",saved.Id,
                $"Required: {checks.Count(x=>x.Required)}, completed: {checks.Count(x=>x.Complete)} of {checks.Length}");
        if(release && checklistChanged){
            foreach(var item in checks){
                var before=item.Id.HasValue?beforeChecks.FirstOrDefault(x=>x.Id==item.Id):null;
                if(before==item)continue;
                var action=before==null?"Release check added":!before.Complete&&item.Complete?"Release check completed":
                    before.Complete&&!item.Complete?"Release check reopened":"Release check modified";
                Audit(db,actor,action,saved.Id,JsonSerializer.Serialize(new {before,after=item},JsonSerializerOptions.Web));
            }
            foreach(var before in beforeChecks.Where(x=>!x.Id.HasValue || !checks.Any(y=>y.Id==x.Id)))
                Audit(db,actor,"Release check removed",saved.Id,JsonSerializer.Serialize(new {before},JsonSerializerOptions.Web));
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.Ok(saved);
    }

    static async Task<IResult> SprintMetrics(Guid id, WorkDb db, HttpContext ctx, IConfiguration config)
    {
        if (!Mine(ctx).Any(m=>m.TeamId==id)) return Results.NotFound();
        var zone=TimeZoneInfo.FindSystemTimeZoneById(config["WorkspaceZone"]??"Africa/Addis_Ababa");
        DateOnly Day(DateTimeOffset at)=>DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at,zone).DateTime);
        var today=Day(DateTimeOffset.UtcNow);
        var plans=await db.Plans.Where(p=>p.TeamId==id && p.Kind=="Sprint").OrderBy(p=>p.Start).ToListAsync();
        var history=await db.Changes.Where(c=>db.Tickets.Any(t=>t.Id==c.TicketId && t.TeamId==id))
            .OrderBy(c=>c.At).ThenBy(c=>c.Revision).Select(c=>new {c.At,c.Snapshot}).ToListAsync();
        var events=history.Select(c=>(day:Day(c.At),ticket:JsonSerializer.Deserialize<Ticket>(c.Snapshot,JsonSerializerOptions.Web)!)).ToList();
        var closures=await db.SprintCloses.Where(c=>db.Plans.Any(p=>p.Id==c.Id && p.TeamId==id)).ToDictionaryAsync(c=>c.Id);
        var result=new List<object>();
        foreach(var p in plans)
        {
            var latest=new Dictionary<Guid,Ticket>();
            var points=new List<object>();
            var end=p.End<today?p.End:today;
            var closure=closures.GetValueOrDefault(p.Id);
            if(closure!=null && Day(closure.At)<end)end=Day(closure.At);
            var cursor=0;
            var stride=Math.Max(1,(end.DayNumber-p.Start.DayNumber+364)/365);
            for(int n=p.Start.DayNumber;n<=end.DayNumber;n+=stride)
            {
                var day=DateOnly.FromDayNumber(Math.Min(n+stride-1,end.DayNumber));
                while(cursor<events.Count && events[cursor].day<=day)
                {
                    var t=events[cursor++].ticket;
                    latest[t.Id]=t;
                }
                var scope=latest.Values.Where(t=>t.SprintId==p.Id).ToArray();
                points.Add(new {day,scope=scope.Length,remaining=scope.Count(t=>t.Status!="Done")});
            }
            result.Add(new {p.Id,p.Name,p.Closed,points,
                completed=closure?.Completed ?? await db.Tickets.CountAsync(t=>t.SprintId==p.Id && t.Status=="Done")});
        }
        return Results.Ok(result);
    }
}
