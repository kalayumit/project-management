using Microsoft.EntityFrameworkCore;

public record ProductUpdate(string Name,string? Description,Guid? LeadId,int ProjectRevision);

public static partial class WorkApi
{
    static async Task<IResult> UpdateProduct(Guid id,ProductUpdate input,WorkDb db,HttpContext ctx)
    {
        var teams=await db.Areas.Where(a=>a.Id==id&&a.Kind=="Product").Select(a=>a.Teams).SingleOrDefaultAsync();
        if(teams==null||teams.Length==0||teams.Except(Mine(ctx).Where(Lead).Select(m=>m.TeamId)).Any())
            return Results.NotFound();
        if(string.IsNullOrWhiteSpace(input.Name)||input.Name.Length>160)return Results.BadRequest();
        await using var tx=await db.Database.BeginTransactionAsync();
        foreach(var team in teams.Order()){
            await LockTeam(db,team);
            var actor=await CurrentActor(db,ctx,team);
            if(actor==null||!Lead(actor))return Results.StatusCode(403);
        }
        var product=await db.Areas.SingleAsync(a=>a.Id==id);
        if(product.Archived||product.ProjectRevision!=input.ProjectRevision||!teams.SequenceEqual(product.Teams))
            return Results.Conflict();
        var updated=product with {Name=input.Name.Trim(),Description=input.Description?.Trim(),
            LeadId=input.LeadId,ProjectRevision=product.ProjectRevision+1};
        if(!await ValidProjectDetails(db,updated))return Results.BadRequest();
        db.Entry(product).CurrentValues.SetValues(updated);
        foreach(var team in teams)
            Audit(db,Mine(ctx).Single(m=>m.TeamId==team),"Product updated",id,$"{updated.Name} · revision {updated.ProjectRevision}");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.Ok(updated);
    }
}
