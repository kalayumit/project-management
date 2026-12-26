using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

[DbContext(typeof(WorkDb))]
[Migration("20261227000500_ProjectWorkspace")]
public sealed class ProjectWorkspaceMigration : Migration
{
    protected override void Up(MigrationBuilder m)=>m.Sql("""
        ALTER TABLE "Areas" ADD "Contributors" uuid[], ADD "ProjectRevision" integer NOT NULL DEFAULT 0;
        """);
    protected override void Down(MigrationBuilder m)=>m.Sql("""
        ALTER TABLE "Areas" DROP COLUMN "Contributors", DROP COLUMN "ProjectRevision";
        """);
}

public record ProjectUpdate(Guid TeamId,string Name,string? Description,DateOnly? StartDate,
    DateOnly? TargetDate,Guid? LeadId,Guid[]? Contributors,int ProjectRevision);

public static partial class WorkApi
{
    static async Task<IResult> UpdateProject(Guid id,ProjectUpdate input,WorkDb db,HttpContext ctx)
    {
        if(!Mine(ctx).Any(m=>m.TeamId==input.TeamId&&Lead(m)))return Results.StatusCode(403);
        if(string.IsNullOrWhiteSpace(input.Name)||input.Name.Length>160)return Results.BadRequest();
        await using var tx=await db.Database.BeginTransactionAsync();
        await LockTeam(db,input.TeamId);
        var actor=await CurrentActor(db,ctx,input.TeamId);
        if(actor==null||!Lead(actor))return Results.StatusCode(403);
        var area=await db.Areas.FindAsync(id);
        if(area==null||area.Kind!="Project"||area.Teams.Length!=1||area.Teams[0]!=input.TeamId)
            return Results.NotFound();
        if(area.Archived||area.ProjectRevision!=input.ProjectRevision||
            await db.Areas.AnyAsync(a=>a.Id==area.ProductId&&a.Archived))return Results.Conflict();
        var ids=(input.Contributors??area.Contributors??[]).Distinct().ToArray();
        if(await db.Members.CountAsync(m=>m.TeamId==input.TeamId&&m.Active&&ids.Contains(m.Id))!=ids.Length)
            return Results.BadRequest();
        var updated=area with { Name=input.Name.Trim(),Description=input.Description?.Trim(),
            StartDate=input.StartDate,TargetDate=input.TargetDate,LeadId=input.LeadId,
            Contributors=ids,ProjectRevision=area.ProjectRevision+1 };
        if(!await ValidProjectDetails(db,updated))return Results.BadRequest();
        db.Entry(area).CurrentValues.SetValues(updated);
        Audit(db,actor,"Project updated",id,$"{updated.Name} · revision {updated.ProjectRevision} · {ids.Length} contributors");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.Ok(updated);
    }

    static async Task<IResult> ProjectFeed(Guid id,Guid team,WorkDb db,HttpContext ctx)
    {
        if(!Mine(ctx).Any(m=>m.TeamId==team)||
           !await db.Areas.AnyAsync(a=>a.Id==id&&a.Kind=="Project"&&a.Teams.Contains(team)))return Results.NotFound();
        var tasks=db.Tickets.Where(t=>t.AreaId==id&&t.TeamId==team);
        var activity=await (from change in db.Changes join task in tasks on change.TicketId equals task.Id
            orderby change.At descending,change.Id
            select new {change.Id,change.Actor,change.At,change.TicketId,change.Revision,task.Title})
            .Take(50).ToListAsync();
        var files=await (from note in db.Notes join task in tasks on note.TicketId equals task.Id
            where note.Filename!=null orderby note.At descending
            select new {note.Id,note.Filename,note.At,task.Title}).ToListAsync();
        return Results.Ok(new {activity,files});
    }
}
