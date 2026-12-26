using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

public record LaborBudget(Guid Id,Guid TeamId,Guid AreaId,decimal Amount,decimal Rate,int Revision);
public record TimeSheet(Guid Id,Guid TeamId,Guid MemberId,DateOnly Monday,string State,string Note,
    Guid? Reviewer,int Minutes,int Revision);
public record SheetRequest(Guid TeamId,Guid MemberId,DateOnly Monday,string Action,string? Note,int Revision);
public record LaborCharge(Guid Id,Guid TeamId,Guid SheetId,Guid AreaId,int Minutes,decimal Rate,decimal Cost);

[DbContext(typeof(WorkDb))]
[Migration("20261226000700_Performance")]
public sealed class PerformanceMigration : Migration
{
    protected override void Up(MigrationBuilder m)=>m.Sql("""
        ALTER TABLE "Objectives" ADD "Weight" integer NOT NULL DEFAULT 1, ADD "Rollup" boolean NOT NULL DEFAULT false;
        CREATE TABLE "Budgets" ("Id" uuid PRIMARY KEY, "TeamId" uuid NOT NULL REFERENCES "Teams",
          "AreaId" uuid NOT NULL REFERENCES "Areas","Amount" numeric NOT NULL,"Rate" numeric NOT NULL,
          "Revision" integer NOT NULL, UNIQUE ("TeamId","AreaId"));
        CREATE TABLE "Sheets" ("Id" uuid PRIMARY KEY,"TeamId" uuid NOT NULL REFERENCES "Teams",
          "MemberId" uuid NOT NULL REFERENCES "Members","Monday" date NOT NULL,"State" text NOT NULL,
          "Note" text NOT NULL,"Reviewer" uuid REFERENCES "Members","Minutes" integer NOT NULL,
          "Revision" integer NOT NULL, UNIQUE ("MemberId","Monday"));
        CREATE TABLE "Charges" ("Id" uuid PRIMARY KEY,"TeamId" uuid NOT NULL REFERENCES "Teams",
          "SheetId" uuid NOT NULL REFERENCES "Sheets","AreaId" uuid NOT NULL REFERENCES "Areas",
          "Minutes" integer NOT NULL,"Rate" numeric NOT NULL,"Cost" numeric NOT NULL, UNIQUE ("SheetId","AreaId"));
        """);
    protected override void Down(MigrationBuilder m)=>m.Sql("""
        DROP TABLE "Charges","Sheets","Budgets";
        ALTER TABLE "Objectives" DROP "Weight",DROP "Rollup";
        """);
}

public static partial class WorkApi
{
    static decimal ManualScore(Objective o)=>100m*o.Results.Select((_,i)=>
        Math.Clamp((o.Values[i]-o.Baselines[i])/(o.Targets[i]-o.Baselines[i]),0m,1m)).Average();

    static async Task<List<Objective>> ScoredObjectives(WorkDb db,Guid[] ids)
    {
        var visible=await db.Objectives.AsNoTracking().Where(o=>ids.Contains(o.TeamId)).OrderBy(o=>o.End).ToListAsync();
        var frontier=visible.Where(o=>o.Rollup).Select(o=>o.Id).ToArray();
        if(frontier.Length==0)return visible;
        // Approved links can only descend Company -> Department -> Team. Expose totals, not child records.
        var children=new Dictionary<Guid,Objective>();
        for(int depth=0;depth<2&&frontier.Length>0;depth++){
            var rows=await db.Objectives.AsNoTracking().Where(o=>o.State=="Approved"&&o.ParentId!=null&&
                frontier.Contains(o.ParentId.Value)).ToListAsync();
            foreach(var row in rows)children[row.Id]=row;
            frontier=rows.Where(o=>o.Rollup).Select(o=>o.Id).ToArray();
        }
        var taskIds=children.Values.Where(o=>o.Automatic).SelectMany(o=>o.Tasks).Distinct().ToArray();
        var done=(await db.Tickets.Where(t=>taskIds.Contains(t.Id)&&t.Status=="Done").Select(t=>t.Id).ToListAsync()).ToHashSet();
        var groups=children.Values.ToLookup(o=>o.ParentId);
        decimal Score(Objective o){
            if(!o.Rollup)return o.Automatic?100m*o.Tasks.Count(done.Contains)/o.Tasks.Length:ManualScore(o);
            var rows=groups[o.Id];
            var weight=rows.Sum(v=>(decimal)v.Weight);
            return weight==0?0:rows.Sum(v=>Score(v)*v.Weight)/weight;
        }
        return visible.Select(o=>o.Rollup?o with {Aggregate=Score(o)}:o).ToList();
    }

    static async Task<IResult> SaveBudget(LaborBudget input,WorkDb db,HttpContext ctx)
    {
        var actor=Mine(ctx).FirstOrDefault(m=>m.TeamId==input.TeamId&&Lead(m));
        if(actor==null)return Results.StatusCode(403);
        if(input.Amount is <0 or >1000000000000m||input.Rate is <0 or >10000000m||
            decimal.Round(input.Amount,2)!=input.Amount||decimal.Round(input.Rate,2)!=input.Rate)return Results.BadRequest();
        await using var tx=await db.Database.BeginTransactionAsync();
        await LockTeam(db,actor.TeamId);
        if(!await db.Areas.AnyAsync(a=>a.Id==input.AreaId&&a.Teams.Contains(actor.TeamId)))return Results.BadRequest();
        var old=await db.Budgets.SingleOrDefaultAsync(b=>b.TeamId==input.TeamId&&b.AreaId==input.AreaId);
        if(input.Revision!=(old?.Revision??0))return Results.Conflict();
        var row=input with {Id=old?.Id??Guid.NewGuid(),Revision=input.Revision+1};
        if(old==null)db.Budgets.Add(row);
        else db.Entry(old).CurrentValues.SetValues(row);
        Audit(db,actor,"Labor budget",row.AreaId,"Revision "+row.Revision);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.NoContent();
    }

    static async Task<IResult> ChangeSheet(SheetRequest x,WorkDb db,HttpContext ctx)
    {
        var actor=Mine(ctx).FirstOrDefault(m=>m.TeamId==x.TeamId);
        if(actor==null||actor.Role=="Viewer")return Results.StatusCode(403);
        if(x.Monday==default||x.Monday.DayOfWeek!=DayOfWeek.Monday||x.Monday.Year>9998||
            x.Note?.Length>500)return Results.BadRequest();
        await using var tx=await db.Database.BeginTransactionAsync();
        await LockTeam(db,x.TeamId);
        if(!await db.Members.AnyAsync(m=>m.TeamId==x.TeamId&&m.Id==x.MemberId))return Results.NotFound();
        var old=await db.Sheets.SingleOrDefaultAsync(s=>s.MemberId==x.MemberId&&s.Monday==x.Monday);
        if(x.Revision!=(old?.Revision??0))return Results.Conflict();
        var end=x.Monday.AddDays(7);
        var rows=await (from l in db.WorkLogs join t in db.Tickets on l.TicketId equals t.Id
            where l.MemberId==x.MemberId&&t.TeamId==actor.TeamId&&l.Day>=x.Monday&&l.Day<end
            select new {t.AreaId,l.Minutes}).ToListAsync();
        var minutes=rows.Sum(l=>l.Minutes);
        TimeSheet next;
        if(x.Action=="Submit"){
            if(actor.Id!=x.MemberId||!actor.CanLog)return Results.StatusCode(403);
            if(minutes==0||old!=null&&old.State!="Returned")return Results.Conflict();
            next=new TimeSheet(old?.Id??Guid.NewGuid(),actor.TeamId,actor.Id,x.Monday,"Submitted",
                x.Note?.Trim()??"",null,minutes,x.Revision+1);
        }else{
            if(!Lead(actor)||actor.Id==x.MemberId)return Results.StatusCode(403);
            if(old?.State!="Submitted"||old.Minutes!=minutes)return Results.Conflict();
            if(x.Action=="Return"&&!string.IsNullOrWhiteSpace(x.Note))
                next=old with {State="Returned",Note=x.Note.Trim(),Reviewer=actor.Id,Revision=x.Revision+1};
            else if(x.Action=="Approve"){
                var rates=await db.Budgets.Where(b=>b.TeamId==actor.TeamId).ToDictionaryAsync(b=>b.AreaId);
                foreach(var group in rows.GroupBy(r=>r.AreaId)){
                    if(!rates.TryGetValue(group.Key,out var budget))return Results.BadRequest("Set a budget and rate for every area first.");
                    var time=group.Sum(r=>r.Minutes);
                    db.Charges.Add(new LaborCharge(Guid.NewGuid(),actor.TeamId,old.Id,group.Key,time,budget.Rate,
                        decimal.Round(time*budget.Rate/60m,2,MidpointRounding.AwayFromZero)));
                }
                next=old with {State="Approved",Reviewer=actor.Id,Revision=x.Revision+1};
            }else return Results.BadRequest();
        }
        if(old==null)db.Sheets.Add(next);
        else db.Entry(old).CurrentValues.SetValues(next);
        Audit(db,actor,"Timesheet "+next.State,next.Id,next.Monday.ToString("yyyy-MM-dd"));
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.NoContent();
    }
}
