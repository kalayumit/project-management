using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using System.Text.Json;

public record BriefSubscription(Guid Id,string Email,bool Enabled);
public record BriefChoice(Guid Id,bool Enabled);
public record KnowledgePage(Guid Id,Guid PageId,Guid TeamId,Guid AreaId,string Title,string Body,
    Guid Author,DateTimeOffset At,int Revision)
{
    public Guid? AssetId {get;init;}
    public string? Filename {get;init;}
    public bool Formatted {get;init;}
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public byte[]? Upload {get;init;}
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public bool RemoveAsset {get;init;}
}
public record ProjectKit(Guid Id,Guid TeamId,string Name,Guid[] Steps,bool Sequential,int Revision);
public record KitLaunch(Guid TeamId,Guid KitId,int Revision,string Name,Guid? ProductId,
    string? Description=null, DateOnly? StartDate=null, DateOnly? TargetDate=null, Guid? LeadId=null);

[DbContext(typeof(WorkDb))]
[Migration("20261226001000_TeamTools")]
public sealed class TeamToolsMigration : Migration
{
    protected override void Up(MigrationBuilder m)=>m.Sql("""
        CREATE TABLE "BriefSubscriptions" ("Id" uuid PRIMARY KEY REFERENCES "Members","Email" text NOT NULL,"Enabled" boolean NOT NULL);
        CREATE TABLE "KnowledgePages" ("Id" uuid PRIMARY KEY,"PageId" uuid NOT NULL,"TeamId" uuid REFERENCES "Teams" NOT NULL,
          "AreaId" uuid REFERENCES "Areas" NOT NULL,"Title" text NOT NULL,"Body" text NOT NULL,
          "Author" uuid REFERENCES "Members" NOT NULL,"At" timestamptz NOT NULL,"Revision" integer NOT NULL,
          UNIQUE("PageId","Revision"));
        CREATE TABLE "ProjectKits" ("Id" uuid PRIMARY KEY,"TeamId" uuid REFERENCES "Teams" NOT NULL,
          "Name" text NOT NULL,"Steps" uuid[] NOT NULL,"Sequential" boolean NOT NULL,"Revision" integer NOT NULL);
        """);
    protected override void Down(MigrationBuilder m)=>m.Sql("""DROP TABLE "BriefSubscriptions","KnowledgePages","ProjectKits" """);
}

public static partial class WorkApi
{
    static async Task<Guid[][]> ResourcePools(WorkDb db,Guid[] teams)
    {
        var people=await (from m in db.Members join t in db.Teams on m.TeamId equals t.Id
            where teams.Contains(m.TeamId)&&m.Active&&m.Role!="Viewer"
            select new {t.Workspace,m.Issuer,m.Subject,m.Id}).ToListAsync();
        return people.GroupBy(p=>new {p.Workspace,p.Issuer,p.Subject})
            .Select(g=>g.Select(m=>m.Id).ToArray()).ToArray();
    }

    static async Task<IResult> SubscribeBrief(BriefChoice x,WorkDb db,HttpContext ctx,IConfiguration config)
    {
        var actor=Mine(ctx).FirstOrDefault(m=>m.Id==x.Id);
        if(actor==null||x.Enabled&&!Lead(actor))return Results.StatusCode(403);
        var email=ctx.User.FindFirst("email")?.Value;
        if(x.Enabled&&(string.IsNullOrWhiteSpace(config["Mail:Host"])||
            !string.Equals(ctx.User.FindFirst("email_verified")?.Value,"true",StringComparison.OrdinalIgnoreCase)||
            !System.Net.Mail.MailAddress.TryCreate(email,out var parsed)||parsed.Address!=email))return Results.BadRequest();
        var address=x.Enabled?email!:"";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "BriefSubscriptions" VALUES ({x.Id},{address},{x.Enabled})
            ON CONFLICT ("Id") DO UPDATE SET "Email"=EXCLUDED."Email","Enabled"=EXCLUDED."Enabled"
            """);
        return Results.NoContent();
    }

    static async Task<IResult> SavePage(KnowledgePage input,WorkDb db,HttpContext ctx)
    {
        var actor=Mine(ctx).FirstOrDefault(m=>m.TeamId==input.TeamId&&m.Role!="Viewer");
        if(actor==null)return Results.StatusCode(403);
        if(string.IsNullOrWhiteSpace(input.Title)||input.Title.Length>160||
           string.IsNullOrWhiteSpace(input.Body)||input.Body.Length>20000)return Results.BadRequest();
        await using var tx=await db.Database.BeginTransactionAsync();
        await LockTeam(db,actor.TeamId);
        var area=await db.Areas.FindAsync(input.AreaId);
        if(area==null||!area.Teams.Contains(actor.TeamId)||area.Archived||
           await db.Areas.AnyAsync(a=>a.Id==area.ProductId&&a.Archived))return Results.Conflict();
        var old=await db.KnowledgePages.Where(p=>p.PageId==input.PageId&&p.TeamId==actor.TeamId&&p.AreaId==area.Id)
            .OrderByDescending(p=>p.Revision).FirstOrDefaultAsync();
        if(old==null?input.PageId!=Guid.Empty||input.Revision!=0:old.Revision!=input.Revision)return Results.Conflict();
        Guid? assetId=input.RemoveAsset?null:old?.AssetId;
        string? filename=input.RemoveAsset?null:old?.Filename;
        if(input.Upload!=null){
            if(input.Upload.Length is 0 or >2097152||string.IsNullOrWhiteSpace(input.Filename)||
                input.Filename.Length>128||input.Filename.Any(c=>char.IsControl(c)||c=='/'||c=='\\'))
                return Results.BadRequest();
            assetId=Guid.NewGuid();
            filename=input.Filename.Trim();
            db.PageAssets.Add(new PageAsset(assetId.Value,actor.TeamId,filename,input.Upload));
            await db.SaveChangesAsync();
        }
        var page=new KnowledgePage(Guid.NewGuid(),old?.PageId??Guid.NewGuid(),actor.TeamId,area.Id,
            input.Title.Trim(),input.Body,actor.Id,DateTimeOffset.UtcNow,input.Revision+1){AssetId=assetId,Filename=filename,Formatted=input.Formatted};
        db.KnowledgePages.Add(page);
        Audit(db,actor,"Page saved",page.PageId,"Revision "+page.Revision);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.Ok(page);
    }

    static async Task<IResult> SaveKit(ProjectKit input,WorkDb db,HttpContext ctx)
    {
        var actor=Mine(ctx).FirstOrDefault(m=>m.TeamId==input.TeamId&&Lead(m));
        if(actor==null)return Results.StatusCode(403);
        if(string.IsNullOrWhiteSpace(input.Name)||input.Name.Length>120||input.Steps==null||
           input.Steps.Length is <1 or >30)return Results.BadRequest();
        await using var tx=await db.Database.BeginTransactionAsync();
        await LockTeam(db,actor.TeamId);
        var ids=input.Steps.Distinct().ToArray();
        if(await db.PlanningCards.CountAsync(c=>c.TeamId==actor.TeamId&&c.PlanId==null&&ids.Contains(c.Id))!=ids.Length)
            return Results.BadRequest();
        var old=await db.ProjectKits.SingleOrDefaultAsync(k=>k.Id==input.Id&&k.TeamId==actor.TeamId);
        if(old==null?input.Id!=Guid.Empty||input.Revision!=0:old.Revision!=input.Revision)return Results.Conflict();
        var kit=input with {Id=old?.Id??Guid.NewGuid(),Name=input.Name.Trim(),Revision=input.Revision+1};
        if(old==null)db.ProjectKits.Add(kit);
        else db.Entry(old).CurrentValues.SetValues(kit);
        Audit(db,actor,"Project template saved",kit.Id,kit.Name);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.Ok(kit);
    }

    static async Task<IResult> LaunchKit(KitLaunch x,WorkDb db,HttpContext ctx)
    {
        var actor=Mine(ctx).FirstOrDefault(m=>m.TeamId==x.TeamId&&Lead(m));
        if(actor==null)return Results.StatusCode(403);
        if(string.IsNullOrWhiteSpace(x.Name)||x.Name.Length>160)return Results.BadRequest();
        await using var tx=await db.Database.BeginTransactionAsync();
        await LockTeam(db,x.TeamId);
        actor=await CurrentActor(db,ctx,x.TeamId);
        if(actor==null||!Lead(actor))return Results.StatusCode(403);
        var kit=await db.ProjectKits.SingleOrDefaultAsync(k=>k.TeamId==x.TeamId&&k.Id==x.KitId);
        if(kit==null||kit.Revision!=x.Revision)return Results.Conflict();
        if(x.ProductId!=null&&!await db.Areas.AnyAsync(a=>a.Id==x.ProductId&&a.Kind=="Product"&&
            a.Teams.Contains(x.TeamId)&&!a.Archived))return Results.BadRequest();
        var cards=await db.PlanningCards.Where(c=>c.TeamId==x.TeamId&&c.PlanId==null).ToDictionaryAsync(c=>c.Id);
        var project=new Area(Guid.NewGuid(),"Project",x.Name.Trim(),x.ProductId,[x.TeamId],false,
            x.Description?.Trim(),x.StartDate,x.TargetDate,x.LeadId);
        if(!await ValidProjectDetails(db,project))return Results.BadRequest();
        db.Areas.Add(project);
        await db.SaveChangesAsync();
        var rules=await db.Rules.FindAsync(x.TeamId);
        Guid? previous=null;
        int rank=0;
        foreach(var id in kit.Steps){
            if(!cards.TryGetValue(id,out var card))return Results.Conflict();
            var priority=rules?.HighBugs==true&&card.Kind=="Bug"&&card.Priority is "Normal" or "Low"?"High":card.Priority;
            var task=new Ticket(Guid.NewGuid(),project.Id,x.TeamId,card.Kind,card.Name,card.Body,priority,"Backlog",
                null,null,1,null,null,null,null,null,null,++rank,null,card.EstimateMinutes,
                kit.Sequential&&previous.HasValue?[previous.Value]:null,null,null);
            if(!Flow.Valid(null,task,await db.Policies.FindAsync(x.TeamId),await db.Workflows.FindAsync(x.TeamId))||
                !await CheckLinks(db,task,null,actor))return Results.BadRequest();
            db.Tickets.Add(task);
            await db.SaveChangesAsync();
            db.Changes.Add(new Change(Guid.NewGuid(),task.Id,actor.Id,DateTimeOffset.UtcNow,1,
                JsonSerializer.Serialize(task,JsonSerializerOptions.Web)));
            previous=task.Id;
        }
        Audit(db,actor,"Project created from template",project.Id,kit.Name);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.Ok(project);
    }
}
