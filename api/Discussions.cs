using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

public record PageAsset(Guid Id,Guid TeamId,string Filename,byte[] Data);
public record ProjectPost(Guid Id,Guid TeamId,Guid AreaId,Guid? ParentId,string Channel,string Body,Guid Author,DateTimeOffset At);
public record ThreadSetting(Guid Id,string Mode);
public record ThreadNotice(Guid Id,Guid MemberId,Guid PostId,DateOnly Day,string Kind);
public record ReminderInput(Guid PostId,DateOnly Day);

[DbContext(typeof(WorkDb))]
[Migration("20261226001100_Discussions")]
public sealed class DiscussionsMigration : Migration
{
    protected override void Up(MigrationBuilder m)=>m.Sql("""
        CREATE TABLE "PageAssets" ("Id" uuid PRIMARY KEY,"TeamId" uuid NOT NULL REFERENCES "Teams",
            "Filename" text NOT NULL,"Data" bytea NOT NULL);
        ALTER TABLE "KnowledgePages" ADD "AssetId" uuid REFERENCES "PageAssets", ADD "Filename" text,
            ADD "Formatted" boolean NOT NULL DEFAULT false;
        CREATE TABLE "ProjectPosts" ("Id" uuid PRIMARY KEY,"TeamId" uuid REFERENCES "Teams" NOT NULL,
            "AreaId" uuid REFERENCES "Areas" NOT NULL,"ParentId" uuid REFERENCES "ProjectPosts",
            "Channel" text NOT NULL,"Body" text NOT NULL,"Author" uuid NOT NULL REFERENCES "Members","At" timestamptz NOT NULL);
        CREATE INDEX ON "ProjectPosts" ("TeamId","AreaId","At");
        CREATE TABLE "ThreadSettings" ("Id" uuid PRIMARY KEY REFERENCES "Members","Mode" text NOT NULL);
        CREATE TABLE "ThreadNotices" ("Id" uuid PRIMARY KEY,"MemberId" uuid REFERENCES "Members" NOT NULL,
            "PostId" uuid REFERENCES "ProjectPosts" NOT NULL,"Day" date NOT NULL,"Kind" text NOT NULL,
            UNIQUE("MemberId","PostId","Kind"));
        """);
    protected override void Down(MigrationBuilder m)=>m.Sql("""
        DROP TABLE "ThreadNotices","ThreadSettings","ProjectPosts";
        ALTER TABLE "KnowledgePages" DROP "AssetId",DROP "Filename",DROP "Formatted";
        DROP TABLE "PageAssets";
        """);
}
public static partial class WorkApi
{
    static void MapDiscussions(RouteGroupBuilder api)
    {
        api.MapGet("/knowledge/{pageId:guid}/history",async Task<IResult>(Guid pageId,int before,WorkDb db,HttpContext ctx)=>{
            if(before<1)return Results.BadRequest();
            var ids=Mine(ctx).Select(m=>m.TeamId).ToArray();
            var pages=db.KnowledgePages.AsNoTracking().Where(p=>p.PageId==pageId&&ids.Contains(p.TeamId));
            if(!await pages.AnyAsync())return Results.NotFound();
            return Results.Ok(await pages.Where(p=>p.Revision<before).OrderByDescending(p=>p.Revision).Take(10).ToListAsync());
        });
        api.MapGet("/page-files/{id:guid}",async Task<IResult>(Guid id,WorkDb db,HttpContext ctx)=>{
            var ids=Mine(ctx).Select(m=>m.TeamId).ToArray();
            var file=await db.PageAssets.SingleOrDefaultAsync(f=>f.Id==id&&ids.Contains(f.TeamId));
            if(file==null)return Results.NotFound();
            ctx.Response.Headers.CacheControl="private, no-store";
            ctx.Response.Headers["X-Content-Type-Options"]="nosniff";
            return Results.File(file.Data,"application/octet-stream",file.Filename);
        });
        api.MapPost("/discussions",PublishPost);
        api.MapPost("/thread-settings",async Task<IResult>(ThreadSetting s,WorkDb db,HttpContext ctx)=>{
            if(!Mine(ctx).Any(m=>m.Id==s.Id))return Results.StatusCode(403);
            if(s.Mode is not ("All" or "Replies" or "Off"))return Results.BadRequest();
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "ThreadSettings" VALUES ({s.Id},{s.Mode})
                ON CONFLICT ("Id") DO UPDATE SET "Mode"=EXCLUDED."Mode"
                """);
            return Results.NoContent();
        });
        api.MapPost("/reminders",async Task<IResult>(ReminderInput x,WorkDb db,HttpContext ctx,IConfiguration config)=>{
            var post=await db.ProjectPosts.FindAsync(x.PostId);
            var actor=Mine(ctx).FirstOrDefault(m=>m.TeamId==post?.TeamId);
            if(actor==null)return Results.NotFound();
            var today=DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow,
                config["WorkspaceZone"]??"Africa/Addis_Ababa"));
            if(x.Day<today)return Results.BadRequest();
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "ThreadNotices" ("Id","MemberId","PostId","Day","Kind")
                VALUES ({Guid.NewGuid()},{actor.Id},{x.PostId},{x.Day},'Reminder')
                ON CONFLICT ("MemberId","PostId","Kind") DO UPDATE SET "Day"=EXCLUDED."Day"
                """);
            return Results.NoContent();
        });
        api.MapPost("/notices/{id:guid}/read",async Task<IResult>(Guid id,WorkDb db,HttpContext ctx)=>{
            var ids=Mine(ctx).Select(m=>m.Id).ToArray();
            await db.ThreadNotices.Where(n=>n.Id==id&&ids.Contains(n.MemberId)).ExecuteDeleteAsync();
            return Results.NoContent();
        });
    }

    static async Task<IResult> PublishPost(ProjectPost x,WorkDb db,HttpContext ctx,IConfiguration config)
    {
        var actor=Mine(ctx).FirstOrDefault(m=>m.TeamId==x.TeamId);
        if(actor==null||actor.Role=="Viewer"||!actor.CanComment)return Results.StatusCode(403);
        if(string.IsNullOrWhiteSpace(x.Body)||x.Body.Length>4000)return Results.BadRequest();
        await using var tx=await db.Database.BeginTransactionAsync();
        await LockTeam(db,actor.TeamId);
        var area=await db.Areas.FindAsync(x.AreaId);
        if(area==null||!area.Teams.Contains(actor.TeamId)||area.Archived||
            await db.Areas.AnyAsync(a=>a.Id==area.ProductId&&a.Archived))return Results.Conflict();
        var root=x.ParentId==null?null:await db.ProjectPosts.SingleOrDefaultAsync(p=>p.Id==x.ParentId&&
            p.TeamId==actor.TeamId&&p.AreaId==area.Id&&p.ParentId==null);
        if(x.ParentId!=null&&root==null)return Results.BadRequest();
        var channel=root?.Channel??x.Channel?.Trim();
        if(string.IsNullOrWhiteSpace(channel)||channel.Length>60||channel.Any(char.IsControl))return Results.BadRequest();
        var post=x with {Id=Guid.NewGuid(),Channel=channel,Body=x.Body.Trim(),Author=actor.Id,At=DateTimeOffset.UtcNow};
        db.ProjectPosts.Add(post);
        await db.SaveChangesAsync();
        var participants=await db.ProjectPosts.Where(p=>p.TeamId==actor.TeamId&&p.AreaId==area.Id&&
            (p.Id==x.ParentId||p.ParentId==x.ParentId&&x.ParentId!=null)).Select(p=>p.Author).Distinct().ToListAsync();
        var targets=await (from m in db.Members where m.TeamId==actor.TeamId&&m.Active&&m.Id!=actor.Id
            select new {m.Id,Mode=db.ThreadSettings.Where(s=>s.Id==m.Id).Select(s=>s.Mode).FirstOrDefault()}).ToListAsync();
        var day=DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow,
            config["WorkspaceZone"]??"Africa/Addis_Ababa"));
        foreach(var t in targets)
            if(t.Mode=="All"||((t.Mode??"Replies")=="Replies"&&participants.Contains(t.Id)))
                db.ThreadNotices.Add(new ThreadNotice(Guid.NewGuid(),t.Id,post.Id,day,"Discussion"));
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.Ok(post);
    }
}
