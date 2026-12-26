using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

public record ProjectForecast(Guid Id,Guid TeamId,Guid AreaId,decimal OriginalLabor,decimal OriginalOther,
    DateOnly OriginalFinish,decimal Other,DateOnly Finish,int Revision)
{
    public int WarningPercent { get; init; }=85;
    public int GraceDays { get; init; }
}
public record ProjectExpense(Guid Id,Guid TeamId,Guid AreaId,Guid Actor,DateOnly Day,string Category,
    string Reference,decimal Amount,string? VoidReason)
{
    public string State { get; init; }="Submitted";
    public Guid? Reviewer { get; init; }
    public string? Decision { get; init; }
}
public record Reservation(Guid Id,Guid TeamId,Guid AreaId,Guid MemberId,DateOnly Monday,int Minutes,int Revision);
public record ControlInput(Guid TeamId,Guid AreaId,string Action,int Revision,int BudgetRevision,
    decimal? Amount,DateOnly? Day,string? Category,string? Reference,Guid? ExpenseId,Guid? MemberId,int? Minutes)
{
    public int? WarningPercent { get; init; }
    public int? GraceDays { get; init; }
}

[DbContext(typeof(WorkDb))]
[Migration("20261226000800_ProjectControls")]
public sealed class ControlsMigration : Migration
{
    protected override void Up(MigrationBuilder m)=>m.Sql("""
        CREATE TABLE "Forecasts" ("Id" uuid PRIMARY KEY,"TeamId" uuid NOT NULL REFERENCES "Teams",
          "AreaId" uuid NOT NULL REFERENCES "Areas","OriginalLabor" numeric NOT NULL,"OriginalOther" numeric NOT NULL,
          "OriginalFinish" date NOT NULL,"Other" numeric NOT NULL,"Finish" date NOT NULL,
          "Revision" integer NOT NULL, UNIQUE("TeamId","AreaId"));
        CREATE TABLE "Expenses" ("Id" uuid PRIMARY KEY,"TeamId" uuid NOT NULL REFERENCES "Teams",
          "AreaId" uuid NOT NULL REFERENCES "Areas","Actor" uuid NOT NULL REFERENCES "Members",
          "Day" date NOT NULL,"Category" text NOT NULL,"Reference" text NOT NULL,"Amount" numeric NOT NULL,"VoidReason" text);
        CREATE UNIQUE INDEX expense_ref ON "Expenses" ("TeamId","AreaId",lower("Reference")) WHERE "VoidReason" IS NULL;
        CREATE TABLE "Reservations" ("Id" uuid PRIMARY KEY,"TeamId" uuid NOT NULL REFERENCES "Teams",
          "AreaId" uuid NOT NULL REFERENCES "Areas","MemberId" uuid NOT NULL REFERENCES "Members",
          "Monday" date NOT NULL,"Minutes" integer NOT NULL,"Revision" integer NOT NULL,
          UNIQUE("AreaId","MemberId","Monday"));
        """);
    protected override void Down(MigrationBuilder m)=>m.Sql("""DROP TABLE "Reservations","Expenses","Forecasts" """);
}

public static partial class WorkApi
{
    static async Task<IResult> SaveControl(ControlInput x,WorkDb db,HttpContext ctx,IConfiguration config)
    {
        var actor=Mine(ctx).FirstOrDefault(m=>m.TeamId==x.TeamId&&Lead(m));
        if(actor==null)return Results.StatusCode(403);
        await using var tx=await db.Database.BeginTransactionAsync();
        await LockTeam(db,x.TeamId);
        var area=await db.Areas.FromSqlInterpolated(
            $"""SELECT * FROM "Areas" WHERE "Id"={x.AreaId} FOR UPDATE""").SingleOrDefaultAsync();
        if(area==null||!area.Teams.Contains(x.TeamId))return Results.NotFound();
        if(area.Archived||await db.Areas.AnyAsync(a=>a.Id==area.ProductId&&a.Archived))return Results.Conflict();
        if(x.Action is "Plan" or "Expense"){
            if(x.Amount==null||x.Amount<0||x.Amount>1000000000000m||decimal.Round(x.Amount.Value,2)!=x.Amount||
                x.Day==null||x.Day==DateOnly.MinValue)return Results.BadRequest();
        }
        Guid id;
        switch(x.Action){
            case "Plan":
                var budget=await db.Budgets.SingleOrDefaultAsync(b=>b.TeamId==x.TeamId&&b.AreaId==x.AreaId);
                if(budget==null||x.BudgetRevision!=budget.Revision)return Results.Conflict();
                var old=await db.Forecasts.SingleOrDefaultAsync(b=>b.TeamId==x.TeamId&&b.AreaId==x.AreaId);
                if((old?.Revision??0)!=x.Revision)return Results.Conflict();
                var row=new ProjectForecast(old?.Id??Guid.NewGuid(),x.TeamId,x.AreaId,old?.OriginalLabor??budget.Amount,
                    old?.OriginalOther??x.Amount!.Value,old?.OriginalFinish??x.Day!.Value,x.Amount!.Value,x.Day!.Value,x.Revision+1)
                {WarningPercent=old?.WarningPercent??85,GraceDays=old?.GraceDays??0};
                if(old==null)db.Forecasts.Add(row);
                else db.Entry(old).CurrentValues.SetValues(row);
                id=row.Id;
                break;
            case "Thresholds":
                if(x.WarningPercent is not int warning||warning<1||warning>100||
                    x.GraceDays is not int grace||grace<0||grace>90)return Results.BadRequest();
                var plan=await db.Forecasts.SingleOrDefaultAsync(p=>p.TeamId==x.TeamId&&p.AreaId==x.AreaId);
                if(plan==null||plan.Revision!=x.Revision)return Results.Conflict();
                db.Entry(plan).CurrentValues.SetValues(plan with {WarningPercent=warning,GraceDays=grace,Revision=plan.Revision+1});
                id=plan.Id;
                break;
            case "ApproveExpense":
            case "RejectExpense":
                var pending=await db.Expenses.SingleOrDefaultAsync(e=>e.Id==x.ExpenseId&&e.TeamId==x.TeamId&&e.AreaId==x.AreaId);
                if(pending==null||pending.State!="Submitted"||pending.VoidReason!=null)return Results.Conflict();
                if(pending.Actor==actor.Id)return Results.StatusCode(403);
                bool reject=x.Action=="RejectExpense";
                if(reject&&(string.IsNullOrWhiteSpace(x.Reference)||x.Reference.Length>250))return Results.BadRequest();
                db.Entry(pending).CurrentValues.SetValues(pending with {Reviewer=actor.Id,
                    Decision=reject?x.Reference!.Trim():null,State=reject?"Rejected":"Approved"});
                id=pending.Id;
                break;
            case "Expense":
                var today=DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(
                    DateTime.UtcNow,config["WorkspaceZone"]??"Africa/Addis_Ababa"));
                if(x.Amount<=0||x.Day>today||string.IsNullOrWhiteSpace(x.Reference)||x.Reference.Length>120||
                    x.Category is not ("Equipment" or "Travel" or "Services" or "Licenses" or "Other"))
                    return Results.BadRequest();
                var reference=x.Reference.Trim();
                if(await db.Expenses.AnyAsync(e=>e.TeamId==x.TeamId&&e.AreaId==x.AreaId&&e.VoidReason==null&&
                    e.Reference.ToLower()==reference.ToLower()))return Results.Conflict();
                id=Guid.NewGuid();
                db.Expenses.Add(new ProjectExpense(id,x.TeamId,x.AreaId,actor.Id,x.Day!.Value,x.Category,
                    reference,x.Amount!.Value,null));
                break;
            case "Void":
                if(string.IsNullOrWhiteSpace(x.Reference)||x.Reference.Length>250)return Results.BadRequest();
                var expense=await db.Expenses.SingleOrDefaultAsync(e=>e.TeamId==x.TeamId&&e.AreaId==x.AreaId&&e.Id==x.ExpenseId);
                if(expense==null||expense.VoidReason!=null)return Results.Conflict();
                db.Entry(expense).CurrentValues.SetValues(expense with {VoidReason=x.Reference.Trim()});
                id=expense.Id;
                break;
            case "Reserve":
                if(x.Day is not DateOnly monday||monday==default||monday.DayOfWeek!=DayOfWeek.Monday||
                    x.Minutes is not int minutes||minutes<0||minutes>10080||x.MemberId is not Guid member||
                    !await db.Members.AnyAsync(m=>m.Id==member&&m.TeamId==x.TeamId&&m.Active&&m.Role!="Viewer"))
                    return Results.BadRequest();
                var prior=await db.Reservations.SingleOrDefaultAsync(r=>r.TeamId==x.TeamId&&r.AreaId==x.AreaId&&
                    r.MemberId==member&&r.Monday==monday);
                if((prior?.Revision??0)!=x.Revision)return Results.Conflict();
                var booking=new Reservation(prior?.Id??Guid.NewGuid(),x.TeamId,x.AreaId,member,monday,minutes,x.Revision+1);
                if(prior==null)db.Reservations.Add(booking);
                else db.Entry(prior).CurrentValues.SetValues(booking);
                id=booking.Id;
                break;
            default:return Results.BadRequest();
        }
        Audit(db,actor,"Project "+x.Action,id,x.AreaId.ToString());
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.NoContent();
    }
}
