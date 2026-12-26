using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

public record Department(Guid Id,Guid Workspace,string Name);
public record TeamPlacement(Guid Id,Guid DepartmentId,Guid? ParentId,int Revision);
public record StructureInput(Guid TeamId,string? Name,Guid? DepartmentId,Guid? ParentId,int Revision);
public record QuarterInput(Guid ObjectiveId,Guid TeamId,int Year,int Quarter,string Notes,int Revision);
public record QuarterReview(Guid Id,Guid TeamId,Guid ObjectiveId,int Year,int Quarter,
    decimal Score,string Notes,Guid Actor,DateTimeOffset At,int Revision);

[DbContext(typeof(WorkDb))]
[Migration("20261226000600_Organization")]
public sealed class OrganizationMigration : Migration
{
    protected override void Up(MigrationBuilder m)=>m.Sql("""
        CREATE TABLE "Departments" ("Id" uuid PRIMARY KEY,"Workspace" uuid NOT NULL REFERENCES workspaces,
            "Name" text NOT NULL, UNIQUE("Workspace","Name"));
        CREATE TABLE "Placements" ("Id" uuid PRIMARY KEY REFERENCES "Teams",
            "DepartmentId" uuid NOT NULL REFERENCES "Departments","ParentId" uuid REFERENCES "Teams",
            "Revision" integer NOT NULL);
        ALTER TABLE "Objectives" ADD "Level" text NOT NULL DEFAULT 'Team',
            ADD "ParentId" uuid REFERENCES "Objectives", ADD "Automatic" boolean NOT NULL DEFAULT false;
        CREATE TABLE "QuarterReviews" ("Id" uuid PRIMARY KEY,"TeamId" uuid NOT NULL REFERENCES "Teams",
            "ObjectiveId" uuid NOT NULL REFERENCES "Objectives","Year" integer NOT NULL,"Quarter" integer NOT NULL,
            "Score" numeric NOT NULL,"Notes" text NOT NULL,"Actor" uuid NOT NULL REFERENCES "Members",
            "At" timestamptz NOT NULL,"Revision" integer NOT NULL,UNIQUE("ObjectiveId","Year","Quarter"));
        """);
    protected override void Down(MigrationBuilder m)=>m.Sql("""
        DROP TABLE "QuarterReviews","Placements","Departments";
        ALTER TABLE "Objectives" DROP "Level", DROP "ParentId", DROP "Automatic";
        """);
}

public static partial class WorkApi
{
    static async Task<bool> WorkspaceAdmin(WorkDb db,HttpContext ctx,Guid workspace)
    {
        var admins=Mine(ctx).Where(m=>m.Role=="Admin").Select(m=>m.TeamId).ToArray();
        return !await db.Teams.AnyAsync(t=>t.Workspace==workspace&&!admins.Contains(t.Id));
    }

    static async Task<IResult> SaveStructure(StructureInput x,WorkDb db,HttpContext ctx)
    {
        var actor=Mine(ctx).FirstOrDefault(m=>m.TeamId==x.TeamId&&m.Role=="Admin");
        if(actor==null)return Results.StatusCode(403);
        var workspace=(await db.Teams.SingleAsync(t=>t.Id==x.TeamId)).Workspace;
        if(!await WorkspaceAdmin(db,ctx,workspace))return Results.StatusCode(403);
        await using var tx=await db.Database.BeginTransactionAsync();
        // Serialize all placement changes in this workspace before walking parent paths.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({workspace.ToString()}))");
        await LockTeam(db,x.TeamId);
        if(x.DepartmentId==null){
            if(string.IsNullOrWhiteSpace(x.Name)||x.Name.Length>100)return Results.BadRequest();
            var d=new Department(Guid.NewGuid(),workspace,x.Name.Trim());
            if(await db.Departments.AnyAsync(v=>v.Workspace==workspace && v.Name==d.Name))return Results.Conflict();
            db.Departments.Add(d);
            Audit(db,actor,"Department created",d.Id,d.Name);
        }else{
            if(!await db.Departments.AnyAsync(d=>d.Id==x.DepartmentId&&d.Workspace==workspace))return Results.BadRequest();
            var old=await db.Placements.FindAsync(x.TeamId);
            if((old?.Revision??0)!=x.Revision)return Results.Conflict();
            if(old!=null&&old.DepartmentId!=x.DepartmentId&&
               (await db.Placements.AnyAsync(p=>p.ParentId==x.TeamId)||
                await db.Objectives.AnyAsync(o=>o.TeamId==x.TeamId&&(o.Level=="Department"||o.ParentId!=null))))
                return Results.Conflict();
            var seen=new HashSet<Guid>{x.TeamId};
            var parent=x.ParentId;
            while(parent is Guid id){
                var node=await db.Placements.FindAsync(id);
                if(node==null||node.DepartmentId!=x.DepartmentId||!seen.Add(id))return Results.BadRequest();
                parent=node.ParentId;
            }
            var row=new TeamPlacement(x.TeamId,x.DepartmentId.Value,x.ParentId,x.Revision+1);
            if(old==null)db.Placements.Add(row);
            else db.Entry(old).CurrentValues.SetValues(row);
            Audit(db,actor,"Team placement",x.TeamId,row.DepartmentId.ToString());
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.NoContent();
    }

    static async Task<bool> ValidAlignment(WorkDb db,HttpContext ctx,Objective x,Member actor)
    {
        var workspace=(await db.Teams.SingleAsync(t=>t.Id==actor.TeamId)).Workspace;
        if(x.Level=="Company")return x.ParentId==null&&await WorkspaceAdmin(db,ctx,workspace);
        if(x.Level is not ("Team" or "Department"))return false;
        if(x.ParentId==null)return x.Level=="Team";
        var ids=Mine(ctx).Select(m=>m.TeamId).ToArray();
        var parent=await db.Objectives.SingleOrDefaultAsync(o=>o.Id==x.ParentId&&ids.Contains(o.TeamId));
        if(parent==null||parent.State!="Approved"||!await db.Teams.AnyAsync(t=>t.Id==parent.TeamId&&t.Workspace==workspace))
            return false;
        var place=await db.Placements.FindAsync(actor.TeamId);
        if(place==null)return false;
        if(x.Level=="Department")return parent.Level=="Company"&&actor.Role=="Admin";
        return parent.Level=="Department"&&await db.Placements.AnyAsync(p=>p.Id==parent.TeamId&&p.DepartmentId==place.DepartmentId);
    }

    static async Task<IResult> ReviewQuarter(QuarterInput x,WorkDb db,HttpContext ctx)
    {
        var actor=Mine(ctx).FirstOrDefault(m=>m.TeamId==x.TeamId&&Lead(m));
        if(actor==null)return Results.StatusCode(403);
        if(x.Year is <1900 or >9998||x.Quarter is <1 or >4||string.IsNullOrWhiteSpace(x.Notes)||x.Notes.Length>2000)
            return Results.BadRequest();
        await using var tx=await db.Database.BeginTransactionAsync();
        await LockTeam(db,x.TeamId);
        var o=await db.Objectives.SingleOrDefaultAsync(v=>v.Id==x.ObjectiveId&&v.TeamId==x.TeamId&&v.State=="Approved");
        var start=new DateOnly(x.Year,3*x.Quarter-2,1);
        if(o==null||o.End<start||o.Start>=start.AddMonths(3)||start>DateOnly.FromDateTime(DateTime.UtcNow))
            return Results.BadRequest();
        if(o.Revision!=x.Revision||await db.QuarterReviews.AnyAsync(r=>r.ObjectiveId==o.Id&&r.Year==x.Year&&r.Quarter==x.Quarter))
            return Results.Conflict();
        var score=o.Automatic
            ? 100m*await db.Tickets.CountAsync(t=>t.TeamId==o.TeamId&&o.Tasks.Contains(t.Id)&&t.Status=="Done")/o.Tasks.Length
            : 100m*o.Results.Select((_,i)=>Math.Clamp((o.Values[i]-o.Baselines[i])/(o.Targets[i]-o.Baselines[i]),0m,1m)).Average();
        var review=new QuarterReview(Guid.NewGuid(),x.TeamId,o.Id,x.Year,x.Quarter,decimal.Floor(score),x.Notes.Trim(),
            actor.Id,DateTimeOffset.UtcNow,o.Revision);
        db.QuarterReviews.Add(review);
        Audit(db,actor,"Quarterly review",o.Id,$"{x.Year} Q{x.Quarter} {review.Score}%");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.Ok(review);
    }
}
