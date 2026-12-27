using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

[DbContext(typeof(WorkDb))]
[Migration("20261225000500_MembershipStatus")]
public sealed class MembershipStatus : Migration
{
    protected override void Up(MigrationBuilder m) =>
        m.Sql("""ALTER TABLE "Members" ADD "Active" boolean NOT NULL DEFAULT true""");
    protected override void Down(MigrationBuilder m) =>
        m.Sql("""ALTER TABLE "Members" DROP "Active" """);
}

public record AccessUpdate(string Role, bool Active, string PreviousRole, bool PreviousActive);

public static partial class WorkApi
{
    static async Task<IResult> ChangeAccess(Guid id, AccessUpdate input, WorkDb db, HttpContext ctx)
    {
        var team = await db.Members.Where(m => m.Id == id).Select(m => m.TeamId).SingleOrDefaultAsync();
        if (!Mine(ctx).Any(m => m.Role == "Admin" && m.TeamId == team)) return Results.NotFound();
        if (input.Role is not ("Lead" or "Member" or "Viewer")) return Results.BadRequest();
        await using var tx = await db.Database.BeginTransactionAsync();
        await LockTeam(db, team);
        var actor = await CurrentActor(db, ctx, team);
        if (actor == null || actor.Role != "Admin") return Results.NotFound();
        var current = await db.Members.SingleOrDefaultAsync(m => m.Id == id && m.TeamId == team);
        if (current == null) return Results.NotFound();
        await db.Entry(current).ReloadAsync();
        if (db.Entry(current).State == EntityState.Detached) return Results.NotFound();
        if (current.Role == "Admin") return Results.StatusCode(403);
        if (current.Role != input.PreviousRole || current.Active != input.PreviousActive)
            return Results.Conflict();
        Audit(db,actor,"Access changed",id,
            $"{current.Role} active={current.Active} to {input.Role} active={input.Active}");
        db.Entry(current).CurrentValues.SetValues(current with { Role = input.Role, Active = input.Active, CanDelivery = current.Role==input.Role && current.CanDelivery });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.NoContent();
    }
}
