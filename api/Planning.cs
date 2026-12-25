using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using System.Text.Json;

public record Plan(Guid Id, Guid TeamId, string Kind, string Name, DateOnly Start, DateOnly End, bool Closed);
public record CloseRequest(Guid? NextId);

[DbContext(typeof(WorkDb))]
[Migration("20261225000400_Planning")]
public sealed class Planning : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        CREATE TABLE "Plans" ("Id" uuid PRIMARY KEY, "TeamId" uuid NOT NULL REFERENCES "Teams",
          "Kind" text NOT NULL CHECK ("Kind" IN ('Sprint','Milestone')), "Name" text NOT NULL,
          "Start" date NOT NULL, "End" date NOT NULL, "Closed" boolean NOT NULL, CHECK ("Start" <= "End"));
        ALTER TABLE "Tickets" ADD "ParentId" uuid REFERENCES "Tickets",
          ADD "SprintId" uuid REFERENCES "Plans", ADD "MilestoneId" uuid REFERENCES "Plans",
          ADD "Rank" integer NOT NULL DEFAULT 0 CHECK ("Rank" >= 0);
        CREATE INDEX ON "Tickets" ("TeamId","SprintId","Rank");
        CREATE INDEX ON "Tickets" ("ParentId");
        """);
    protected override void Down(MigrationBuilder m) => m.Sql("""
        ALTER TABLE "Tickets" DROP "ParentId", DROP "SprintId", DROP "MilestoneId", DROP "Rank";
        DROP TABLE "Plans";
        """);
}

public static partial class WorkApi
{
    static Task LockTeam(WorkDb db, Guid team) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""SELECT 1 FROM "Teams" WHERE "Id"={team} FOR UPDATE""");

    static async Task<bool> ValidPlan(WorkDb db, Member actor, Ticket t, Ticket? old)
    {
        if (t.Rank < 0) return false;
        if (!Lead(actor) && (t.ParentId != old?.ParentId || t.SprintId != old?.SprintId ||
            t.MilestoneId != old?.MilestoneId || t.Rank != old?.Rank)) return false;
        if (t.ParentId is Guid parent && (parent == t.Id ||
            !await db.Tickets.AnyAsync(p => p.Id == parent && p.TeamId == t.TeamId &&
                p.AreaId == t.AreaId && p.ParentId == null) ||
            await db.Tickets.AnyAsync(c => c.ParentId == t.Id))) return false;
        if (t.MilestoneId is Guid milestone && !await db.Plans.AnyAsync(p =>
            p.Id == milestone && p.Kind == "Milestone" && p.TeamId == t.TeamId)) return false;
        if (t.SprintId is Guid sprint && !await db.Plans.AnyAsync(p =>
            p.Id == sprint && p.Kind == "Sprint" && p.TeamId == t.TeamId && !p.Closed)) return false;
        return true;
    }

    static void MapPlans(RouteGroupBuilder api)
    {
        api.MapPost("/plans", async Task<IResult> (Plan plan, WorkDb db, HttpContext ctx) =>
        {
            if (!Mine(ctx).Any(m => m.TeamId == plan.TeamId && Lead(m))) return Results.StatusCode(403);
            if (plan.Kind is not ("Sprint" or "Milestone") || string.IsNullOrWhiteSpace(plan.Name)
                || plan.Name.Length > 120 || plan.Start == default || plan.End < plan.Start)
                return Results.BadRequest();
            var created = plan with { Id = Guid.NewGuid(), Closed = false };
            db.Plans.Add(created);
            await db.SaveChangesAsync();
            return Results.Ok(created);
        });
        api.MapPost("/plans/{id:guid}/close", CloseSprint);
    }

    static async Task<IResult> CloseSprint(Guid id, CloseRequest request, WorkDb db, HttpContext ctx)
    {
        var team = await db.Plans.Where(p => p.Id == id).Select(p => p.TeamId).SingleOrDefaultAsync();
        var actor = Mine(ctx).FirstOrDefault(m => m.TeamId == team && Lead(m));
        if (actor == null) return Results.NotFound();
        await using var tx = await db.Database.BeginTransactionAsync();
        await LockTeam(db, team);
        var sprint = await db.Plans.SingleAsync(p => p.Id == id);
        if (sprint.Kind != "Sprint" || sprint.Closed) return Results.Conflict();
        if (request.NextId is Guid next && !await db.Plans.AnyAsync(p => p.Id == next &&
            p.TeamId == team && p.Kind == "Sprint" && !p.Closed && p.Start > sprint.End))
            return Results.BadRequest();
        var items = await db.Tickets.Where(t => t.TeamId == team && t.SprintId == id &&
            t.Status != "Done").ToListAsync();
        var at = DateTimeOffset.UtcNow;
        foreach (var item in items)
        {
            var moved = item with { SprintId = request.NextId, Revision = item.Revision + 1,
                Reason = "Carried over from " + sprint.Name };
            db.Entry(item).CurrentValues.SetValues(moved);
            db.Changes.Add(new Change(Guid.NewGuid(), item.Id, actor.Id, at, moved.Revision,
                JsonSerializer.Serialize(moved, JsonSerializerOptions.Web)));
        }
        db.SprintCloses.Add(new SprintClose(sprint.Id,at,
            await db.Tickets.CountAsync(t=>t.SprintId==id && t.Status=="Done")));
        db.Entry(sprint).CurrentValues.SetValues(sprint with { Closed = true });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.Ok(new { moved = items.Count });
    }
}
