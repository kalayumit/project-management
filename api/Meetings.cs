using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using System.Text.Json;

public record Meeting(Guid Id, Guid SeriesId, Guid TeamId, Guid AreaId, string Name,
    DateOnly Day, string Notes, string Actions, int Revision);
public record MeetingInput(Guid Id, Guid TeamId, Guid AreaId, string Name, DateOnly Day,
    string Notes, string Actions, int Revision, int Count, int IntervalDays);
public record ActionLink(Guid Id, Guid TeamId, Guid SourceId, string Line, Guid TicketId);
public record CompletionWeek(Guid TeamId, DateOnly Monday, int Total);

[DbContext(typeof(WorkDb))]
[Migration("20261226000400_MeetingActions")]
public sealed class MeetingActions : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        CREATE TABLE "Meetings" ("Id" uuid PRIMARY KEY, "SeriesId" uuid NOT NULL,
            "TeamId" uuid NOT NULL REFERENCES "Teams", "AreaId" uuid NOT NULL REFERENCES "Areas",
            "Name" text NOT NULL, "Day" date NOT NULL, "Notes" text NOT NULL,
            "Actions" text NOT NULL, "Revision" integer NOT NULL);
        CREATE INDEX ON "Meetings" ("TeamId","Day");
        CREATE TABLE "ActionLinks" ("Id" uuid PRIMARY KEY, "TeamId" uuid NOT NULL REFERENCES "Teams",
            "SourceId" uuid NOT NULL, "Line" text NOT NULL, "TicketId" uuid NOT NULL REFERENCES "Tickets",
            UNIQUE ("TeamId","SourceId","Line"));
        """);
    protected override void Down(MigrationBuilder m) => m.Sql("""DROP TABLE "ActionLinks","Meetings" """);
}

public static partial class WorkApi
{
    // Count each task's first transition to Done once, even if later edited or reopened.
    static Task<List<CompletionWeek>> Throughput(WorkDb db,Guid[] teams) =>
        db.Database.SqlQuery<CompletionWeek>($"""
            SELECT team AS "TeamId", date_trunc('week',finished AT TIME ZONE 'UTC')::date AS "Monday",
                count(*)::int AS "Total"
            FROM (SELECT t."TeamId" AS team, min(c."At") AS finished
                  FROM "Changes" c JOIN "Tickets" t ON t."Id"=c."TicketId"
                  WHERE t."TeamId"=ANY({teams}) AND c."Snapshot"::jsonb->>'status'='Done'
                  GROUP BY t."TeamId",t."Id") events
            WHERE finished >= date_trunc('week',now() AT TIME ZONE 'UTC') AT TIME ZONE 'UTC' - interval '28 days'
            GROUP BY 1,2
            """).ToListAsync();

    static async Task<bool> ConvertActions(WorkDb db,Member actor,Guid areaId,Guid source,string name,string actions)
    {
        var area=await db.Areas.FromSqlInterpolated(
            $"""SELECT * FROM "Areas" WHERE "Id"={areaId} FOR UPDATE""").SingleOrDefaultAsync();
        if(area==null || area.Archived || !area.Teams.Contains(actor.TeamId) ||
            await db.Areas.AnyAsync(a=>a.Id==area.ProductId && a.Archived)) return false;
        var lines=actions.Split('\n',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if(lines.Length>30 || lines.Any(s=>s.Length>200)) return false;
        var prior=await db.ActionLinks.Where(l=>l.TeamId==actor.TeamId && l.SourceId==source)
            .Select(l=>l.Line).ToListAsync();
        foreach(var line in lines.Except(prior,StringComparer.OrdinalIgnoreCase)){
            var t=new Ticket(Guid.NewGuid(),areaId,actor.TeamId,"Task",line,name,"Normal","Backlog",
                null,null,1,null,null,null,null,null,null,0,null,null,null,null,null);
            if(!Flow.Valid(null,t,await db.Policies.FindAsync(actor.TeamId),await db.Workflows.FindAsync(actor.TeamId))
                || !await CheckLinks(db,t,null,actor)) return false;
            db.Tickets.Add(t);
            await db.SaveChangesAsync();
            db.ActionLinks.Add(new ActionLink(Guid.NewGuid(),actor.TeamId,source,line,t.Id));
            db.Changes.Add(new Change(Guid.NewGuid(),t.Id,actor.Id,DateTimeOffset.UtcNow,1,
                JsonSerializer.Serialize(t,JsonSerializerOptions.Web)));
        }
        return true;
    }

    static async Task<IResult> SaveMeeting(MeetingInput input,WorkDb db,HttpContext ctx)
    {
        var actor=Mine(ctx).FirstOrDefault(m=>m.TeamId==input.TeamId && Lead(m));
        if(actor==null)return Results.StatusCode(403);
        if(string.IsNullOrWhiteSpace(input.Name)||input.Name.Length>160||input.Notes==null||
            input.Notes.Length>4000||input.Actions==null||input.Actions.Length>2000||
            input.Day==default||input.Count is <1 or >26||input.IntervalDays is <1 or >365||
            input.Day.DayNumber>DateOnly.MaxValue.DayNumber-(input.Count-1)*input.IntervalDays)
            return Results.BadRequest();
        await using var tx=await db.Database.BeginTransactionAsync();
        await LockTeam(db,actor.TeamId);
        var old=await db.Meetings.SingleOrDefaultAsync(m=>m.Id==input.Id && m.TeamId==actor.TeamId);
        if(old==null ? input.Revision!=0 || input.Id!=Guid.Empty :
            input.Count!=1 || old.Revision!=input.Revision || old.AreaId!=input.AreaId) return Results.Conflict();
        var first=new Meeting(old?.Id??Guid.NewGuid(),old?.SeriesId??Guid.NewGuid(),actor.TeamId,
            input.AreaId,input.Name.Trim(),input.Day,input.Notes,input.Actions,input.Revision+1);
        if(!await ConvertActions(db,actor,input.AreaId,first.Id,first.Name,first.Actions))return Results.BadRequest();
        if(old==null)db.Meetings.Add(first);
        else db.Entry(old).CurrentValues.SetValues(first);
        for(int i=1;i<input.Count;i++)db.Meetings.Add(first with {
            Id=Guid.NewGuid(),Day=first.Day.AddDays(i*input.IntervalDays),Notes="",Actions=""});
        Audit(db,actor,"Meeting saved",first.Id,first.Name);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.NoContent();
    }
}
