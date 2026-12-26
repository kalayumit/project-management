using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

public record DashboardSetting(Guid Id,string Issuer,string Subject,bool Queues,bool Links,bool Deadlines,int Days,int Revision);
public record DashboardInput(bool Queues,bool Links,bool Deadlines,int Days,int Revision);

[DbContext(typeof(WorkDb))]
[Migration("20261227000100_DashboardSettings")]
public sealed class DashboardSettingsMigration : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        CREATE TABLE "DashboardSettings" ("Id" uuid PRIMARY KEY, "Issuer" text NOT NULL, "Subject" text NOT NULL,
          "Queues" boolean NOT NULL, "Links" boolean NOT NULL, "Deadlines" boolean NOT NULL,
          "Days" integer NOT NULL CHECK ("Days" IN (0,1,3,7)), "Revision" integer NOT NULL,
          UNIQUE ("Issuer","Subject"));
        """);
    protected override void Down(MigrationBuilder m) => m.DropTable("DashboardSettings");
}

public static partial class WorkApi
{
    static async Task<IResult> SaveDashboard(DashboardInput p, WorkDb db, HttpContext ctx)
    {
        if(p.Days is not (0 or 1 or 3 or 7) || p.Revision<0)return Results.BadRequest();
        var me=Mine(ctx)[0];
        var count=await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "DashboardSettings" ("Id","Issuer","Subject","Queues","Links","Deadlines","Days","Revision")
            SELECT {Guid.NewGuid()},{me.Issuer},{me.Subject},{p.Queues},{p.Links},{p.Deadlines},{p.Days},1
            WHERE {p.Revision}=0 OR EXISTS (SELECT 1 FROM "DashboardSettings" WHERE "Issuer"={me.Issuer} AND "Subject"={me.Subject})
            ON CONFLICT ("Issuer","Subject") DO UPDATE SET
              "Queues"=EXCLUDED."Queues","Links"=EXCLUDED."Links","Deadlines"=EXCLUDED."Deadlines","Days"=EXCLUDED."Days",
              "Revision"="DashboardSettings"."Revision"+1 WHERE "DashboardSettings"."Revision"={p.Revision}
            """);
        return count==1 ? Results.NoContent() : Results.Conflict();
    }
}
