using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

public record Objective(Guid Id, Guid TeamId, string Title, Guid Owner, DateOnly Start, DateOnly End,
    Guid[] Areas, Guid[] Tasks, string[] Results, decimal[] Baselines, decimal[] Targets, decimal[] Values,
    Guid[] Reviewers, Guid Submitter, int Step, string State, string Feedback, int Revision)
{
    public string Level { get; init; } = "Team";
    public Guid? ParentId { get; init; }
    public int Weight { get; init; } = 1;
    public bool Rollup { get; init; }
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public decimal? Aggregate { get; init; }
    public bool Automatic { get; init; }
}
public record ObjectiveRequest(Objective Item, string Action, string? Comment);

[DbContext(typeof(WorkDb))]
[Migration("20261226000500_Objectives")]
public sealed class ObjectiveMigration : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        CREATE TABLE "Objectives" ("Id" uuid PRIMARY KEY, "TeamId" uuid NOT NULL REFERENCES "Teams",
          "Title" text NOT NULL, "Owner" uuid NOT NULL REFERENCES "Members", "Start" date NOT NULL,
          "End" date NOT NULL, "Areas" uuid[] NOT NULL, "Tasks" uuid[] NOT NULL,
          "Results" text[] NOT NULL, "Baselines" numeric[] NOT NULL, "Targets" numeric[] NOT NULL,
          "Values" numeric[] NOT NULL, "Reviewers" uuid[] NOT NULL, "Submitter" uuid NOT NULL REFERENCES "Members",
          "Step" integer NOT NULL, "State" text NOT NULL, "Feedback" text NOT NULL, "Revision" integer NOT NULL);
        CREATE INDEX ON "Objectives" ("TeamId","End");
        """);
    protected override void Down(MigrationBuilder m) => m.DropTable("Objectives");
}

public static partial class WorkApi
{
    static async Task<IResult> SaveObjective(ObjectiveRequest request, WorkDb db, HttpContext ctx)
    {
        var x=request.Item;
        if(x==null || request.Comment?.Length>500)return Results.BadRequest();
        var actor=Mine(ctx).FirstOrDefault(m=>m.TeamId==x.TeamId);
        if(actor==null || actor.Role=="Viewer")return Results.StatusCode(403);
        await using var tx=await db.Database.BeginTransactionAsync();
        await LockTeam(db,actor.TeamId);
        var old=await db.Objectives.SingleOrDefaultAsync(o=>o.Id==x.Id && o.TeamId==actor.TeamId);
        if(old==null ? x.Id!=Guid.Empty || x.Revision!=0 : x.Revision!=old.Revision)return Results.Conflict();
        Objective next;
        switch(request.Action){
            case "Save":
            case "Submit":
                if(!Lead(actor))return Results.StatusCode(403);
                if(old?.State is "Pending" or "Approved")return Results.Conflict();
                if(x.Weight is <1 or >1000 || (x.Rollup&&(x.Automatic||x.Level=="Team")))return Results.BadRequest();
                if(x.Rollup)x=x with {Results=["Weighted progress"],Baselines=[0m],Targets=[100m],Values=[0m]};
                if(x.Automatic){
                    if(x.Tasks==null||x.Tasks.Length==0)return Results.BadRequest();
                    x=x with {Results=["Completed tasks"],Baselines=[0m],Targets=[x.Tasks.Length],Values=[0m]};
                }
                if(string.IsNullOrWhiteSpace(x.Title)||x.Title.Length>200||x.Start==default||x.End<x.Start||
                   x.Results==null||x.Results.Length is <1 or >10||
                   x.Results.Any(s=>string.IsNullOrWhiteSpace(s)||s.Length>160)||
                   x.Baselines?.Length!=x.Results.Length||x.Targets?.Length!=x.Results.Length||
                   x.Values?.Length!=x.Results.Length||x.Targets.Where((t,i)=>t==x.Baselines[i]).Any()||
                   x.Areas==null||x.Tasks==null||x.Reviewers==null||x.Reviewers.Length>5||
                   (request.Action=="Submit"&&x.Reviewers.Length==0)||
                   x.Reviewers.Contains(actor.Id)||x.Reviewers.Distinct().Count()!=x.Reviewers.Length)
                    return Results.BadRequest();
                if(!await ValidAlignment(db,ctx,x,actor))return Results.BadRequest();
                var people=await db.Members.Where(m=>m.TeamId==actor.TeamId && m.Active && m.Role!="Viewer")
                    .Select(m=>m.Id).ToListAsync();
                if(!people.Contains(x.Owner)||x.Reviewers.Except(people).Any()||
                   await db.Areas.CountAsync(a=>x.Areas.Contains(a.Id)&&a.Teams.Contains(actor.TeamId)&&!a.Archived)!=x.Areas.Length||
                   await db.Tickets.CountAsync(t=>x.Tasks.Contains(t.Id)&&t.TeamId==actor.TeamId)!=x.Tasks.Length)
                    return Results.BadRequest();
                next=x with {Id=old?.Id??Guid.NewGuid(),Title=x.Title.Trim(),Submitter=actor.Id,Step=0,
                    State=request.Action=="Submit"?"Pending":"Draft",Feedback=""};
                break;
            case "Approve":
            case "Return":
                if(old?.State!="Pending")return Results.Conflict();
                if(old.Submitter==actor.Id||old.Reviewers[old.Step]!=actor.Id)return Results.StatusCode(403);
                if(request.Action=="Return"&&string.IsNullOrWhiteSpace(request.Comment))return Results.BadRequest();
                var step=old.Step+1;
                next=request.Action=="Return" ? old with {State="Returned",Feedback=request.Comment!.Trim()} :
                    old with {Step=step,State=step==old.Reviewers.Length?"Approved":"Pending"};
                break;
            case "Withdraw":
                if(!Lead(actor))return Results.StatusCode(403);
                if(old?.State!="Pending")return Results.Conflict();
                next=old with {State="Draft",Step=0};
                break;
            case "Check in":
                if(old?.State!="Approved"||old.Automatic||old.Rollup)return Results.Conflict();
                if(!Lead(actor)&&old.Owner!=actor.Id)return Results.StatusCode(403);
                if(x.Values?.Length!=old.Results.Length)return Results.BadRequest();
                next=old with {Values=x.Values};
                break;
            default:return Results.BadRequest();
        }
        next=next with {Revision=x.Revision+1};
        if(old==null)db.Objectives.Add(next);
        else db.Entry(old).CurrentValues.SetValues(next);
        Audit(db,actor,"Objective "+request.Action,next.Id,next.State+" · "+next.Revision+" "+request.Comment);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.Ok(next);
    }
}
