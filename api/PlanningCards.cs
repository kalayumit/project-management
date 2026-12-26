using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using System.Text.Json;

// A null PlanId identifies a team task template. Sprint cards store goal, retrospective and actions.
public record PlanningCard(Guid Id, Guid TeamId, Guid? PlanId, string Name, string Body,
    string Actions, string Kind, string Priority, int? EstimateMinutes, int Revision)
{
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public Guid? ActionAreaId { get; init; }
}
public record RankedItem(Guid Id, int Revision);
public record BacklogOrder(Guid TeamId, RankedItem[] Items);

[DbContext(typeof(WorkDb))]
[Migration("20261226000300_PlanningCards")]
public sealed class PlanningCardsMigration : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        CREATE TABLE "PlanningCards" ("Id" uuid PRIMARY KEY, "TeamId" uuid NOT NULL REFERENCES "Teams",
            "PlanId" uuid UNIQUE REFERENCES "Plans", "Name" text NOT NULL, "Body" text NOT NULL,
            "Actions" text NOT NULL, "Kind" text NOT NULL, "Priority" text NOT NULL,
            "EstimateMinutes" integer, "Revision" integer NOT NULL);
        """);
    protected override void Down(MigrationBuilder m) => m.DropTable("PlanningCards");
}

public static partial class WorkApi
{
    static async Task<IResult> SaveCard(PlanningCard input, WorkDb db, HttpContext ctx)
    {
        var actor=Mine(ctx).FirstOrDefault(m=>m.TeamId==input.TeamId && Lead(m));
        if(actor==null) return Results.StatusCode(403);
        if(string.IsNullOrWhiteSpace(input.Name) || input.Name.Length>200 ||
           input.Body==null || input.Body.Length>4000 || input.Actions==null || input.Actions.Length>2000 ||
           input.Kind is not ("Task" or "Bug") || input.Priority is not ("Low" or "Normal" or "High" or "Urgent") ||
           input.EstimateMinutes is <1 or >1000000) return Results.BadRequest();
        await using var tx=await db.Database.BeginTransactionAsync();
        await LockTeam(db,input.TeamId);
        if(input.PlanId is Guid plan){
            if(!await db.Plans.AnyAsync(p=>p.Id==plan && p.TeamId==input.TeamId && p.Kind=="Sprint"))
                return Results.BadRequest();
            if(await db.PlanningCards.AnyAsync(c=>c.PlanId==plan && c.Id!=input.Id)) return Results.Conflict();
        }
        var old=await db.PlanningCards.SingleOrDefaultAsync(c=>c.TeamId==input.TeamId && c.Id==input.Id);
        if(old==null ? input.Revision!=0 || input.Id!=Guid.Empty :
           old.PlanId!=input.PlanId || old.Revision!=input.Revision) return Results.Conflict();
        var card=input with {Id=old?.Id??Guid.NewGuid(),Name=input.Name.Trim(),Revision=input.Revision+1};
        if(input.ActionAreaId is Guid area && (input.PlanId==null ||
            !await ConvertActions(db,actor,area,card.Id,card.Name,card.Actions))) return Results.BadRequest();
        if(old==null) db.PlanningCards.Add(card);
        else db.Entry(old).CurrentValues.SetValues(card);
        Audit(db,actor,card.PlanId==null?"Template saved":"Sprint review saved",card.Id,card.Name);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.NoContent();
    }

    static async Task<IResult> SaveOrder(BacklogOrder order, WorkDb db, HttpContext ctx)
    {
        var actor=Mine(ctx).FirstOrDefault(m=>m.TeamId==order.TeamId && Lead(m));
        if(actor==null) return Results.StatusCode(403);
        if(order.Items==null || order.Items.Any(i=>i==null) ||
           order.Items.Select(i=>i.Id).Distinct().Count()!=order.Items.Length) return Results.BadRequest();
        await using var tx=await db.Database.BeginTransactionAsync();
        await LockTeam(db,order.TeamId);
        var tasks=await db.Tickets.Where(t=>t.TeamId==order.TeamId && t.SprintId==null &&
            t.Status!="Done" && db.Areas.Any(a=>a.Id==t.AreaId && !a.Archived)).ToDictionaryAsync(t=>t.Id);
        if(tasks.Count!=order.Items.Length || order.Items.Any(i=>!tasks.TryGetValue(i.Id,out var t) ||
            t.Revision!=i.Revision)) return Results.Conflict();
        int rank=0;
        foreach(var item in order.Items){
            var old=tasks[item.Id];
            if(old.Rank==++rank) continue;
            var updated=old with {Rank=rank,Revision=old.Revision+1};
            db.Entry(old).CurrentValues.SetValues(updated);
            db.Changes.Add(new Change(Guid.NewGuid(),old.Id,actor.Id,DateTimeOffset.UtcNow,
                updated.Revision,JsonSerializer.Serialize(updated,JsonSerializerOptions.Web)));
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.NoContent();
    }
}
