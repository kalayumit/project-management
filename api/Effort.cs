using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

public record WorkLog(Guid Id, Guid TicketId, Guid MemberId, DateOnly Day, int Minutes);
public record Allocation(Guid MemberId, DateOnly Monday, int Minutes);

[DbContext(typeof(WorkDb))]
[Migration("20261225000600_Effort")]
public sealed class Effort : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        ALTER TABLE "Tickets" ADD "StartDate" date, ADD "EstimateMinutes" integer,
          ADD CHECK ("EstimateMinutes" BETWEEN 1 AND 1000000), ADD CHECK ("StartDate" <= "Due");
        CREATE TABLE "WorkLogs" ("Id" uuid PRIMARY KEY, "TicketId" uuid NOT NULL REFERENCES "Tickets",
          "MemberId" uuid NOT NULL REFERENCES "Members", "Day" date NOT NULL,
          "Minutes" integer NOT NULL CHECK ("Minutes" BETWEEN 1 AND 1440));
        CREATE INDEX ON "WorkLogs" ("TicketId");
        CREATE TABLE "Allocations" ("MemberId" uuid NOT NULL REFERENCES "Members", "Monday" date NOT NULL,
          "Minutes" integer NOT NULL CHECK ("Minutes" BETWEEN 0 AND 10080), PRIMARY KEY ("MemberId","Monday"));
        """);
    protected override void Down(MigrationBuilder m) => m.Sql("""
        DROP TABLE "Allocations","WorkLogs";
        ALTER TABLE "Tickets" DROP "StartDate", DROP "EstimateMinutes";
        """);
}

public static partial class WorkApi
{
    static void MapEffort(RouteGroupBuilder api)
    {
        api.MapPost("/capacity", async Task<IResult> (Allocation a, WorkDb db, HttpContext ctx) =>
        {
            var member = await db.Members.FindAsync(a.MemberId);
            if (member == null || !Mine(ctx).Any(m => m.TeamId == member.TeamId && Lead(m)))
                return Results.NotFound();
            if (!member.Active || member.Role == "Viewer" || a.Monday == default ||
                a.Monday.DayOfWeek != DayOfWeek.Monday || a.Minutes is < 0 or > 10080)
                return Results.BadRequest();
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "Allocations" VALUES ({a.MemberId},{a.Monday},{a.Minutes})
                ON CONFLICT ("MemberId","Monday") DO UPDATE SET "Minutes"=EXCLUDED."Minutes"
                """);
            return Results.NoContent();
        });
        api.MapPost("/time", async Task<IResult> (WorkLog log, WorkDb db, HttpContext ctx, IConfiguration config) =>
        {
            var actor = await Access(log.TicketId, db, ctx);
            if (actor == null) return Results.NotFound();
            if (actor.Role == "Viewer" || !actor.CanLog) return Results.StatusCode(403);
            var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(
                DateTime.UtcNow, config["WorkspaceZone"] ?? "Africa/Addis_Ababa"));
            if (log.Id == Guid.Empty || log.Day == default || log.Day > today ||
                log.Minutes is < 1 or > 1440) return Results.BadRequest();
            await using var tx = await db.Database.BeginTransactionAsync();
            await LockTeam(db, actor.TeamId);
            var ticket = await db.Tickets.SingleAsync(t => t.Id == log.TicketId);
            if (!Lead(actor) && ticket.Assignee != actor.Id) return Results.StatusCode(403);
            var area = await db.Areas.SingleAsync(a => a.Id == ticket.AreaId);
            if (area.Archived || await db.Areas.AnyAsync(a => a.Id == area.ProductId && a.Archived))
                return Results.Conflict();
            var entry = log with { MemberId = actor.Id };
            var prior = await db.WorkLogs.FindAsync(log.Id);
            if (prior != null) return prior == entry ? Results.NoContent() : Results.Conflict();
            var monday=log.Day.AddDays(-(((int)log.Day.DayOfWeek+6)%7));
            if(await db.Sheets.AnyAsync(s=>s.MemberId==actor.Id && s.Monday==monday && s.State!="Returned"))
                return Results.Conflict();
            var total = await db.WorkLogs.Where(l => l.MemberId == actor.Id && l.Day == log.Day).SumAsync(l => l.Minutes);
            if (total + log.Minutes > 1440) return Results.BadRequest();
            db.WorkLogs.Add(entry);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Results.NoContent();
        });
    }
}
