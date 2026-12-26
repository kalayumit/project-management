using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

public record WeeklyBrief(Guid Id,Guid TeamId,DateOnly Monday,DateTimeOffset Generated,
    int Completed,int Logged,int Open,int Overdue,int Risks,int Pending,decimal Labor,decimal Other,int Conflicts);

[DbContext(typeof(WorkDb))]
[Migration("20261226000900_WeeklyOversight")]
public sealed class WeeklyOversight : Migration
{
    protected override void Up(MigrationBuilder m)=>m.Sql("""
        ALTER TABLE "Expenses" ADD "State" text NOT NULL DEFAULT 'Approved',
          ADD "Reviewer" uuid REFERENCES "Members", ADD "Decision" text;
        ALTER TABLE "Expenses" ALTER COLUMN "State" SET DEFAULT 'Submitted';
        ALTER TABLE "Forecasts" ADD "WarningPercent" integer NOT NULL DEFAULT 85,
          ADD "GraceDays" integer NOT NULL DEFAULT 0;
        CREATE TABLE "WeeklyBriefs" ("Id" uuid PRIMARY KEY,"TeamId" uuid NOT NULL REFERENCES "Teams",
          "Monday" date NOT NULL,"Generated" timestamptz NOT NULL,"Completed" integer NOT NULL,
          "Logged" integer NOT NULL,"Open" integer NOT NULL,"Overdue" integer NOT NULL,"Risks" integer NOT NULL,
          "Pending" integer NOT NULL,"Labor" numeric NOT NULL,"Other" numeric NOT NULL,"Conflicts" integer NOT NULL,
          UNIQUE ("TeamId","Monday"));
        """);
    protected override void Down(MigrationBuilder m)=>m.Sql("""
        DROP TABLE "WeeklyBriefs";
        ALTER TABLE "Forecasts" DROP "WarningPercent", DROP "GraceDays";
        UPDATE "Expenses" SET "VoidReason"='Unapproved at rollback' WHERE "State"<>'Approved' AND "VoidReason" IS NULL;
        ALTER TABLE "Expenses" DROP "State",DROP "Reviewer",DROP "Decision";
        """);
}

public sealed class WeeklyBriefWorker(IServiceScopeFactory scopes,IConfiguration config,
    ILogger<WeeklyBriefWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken token)
    {
        while(!token.IsCancellationRequested){
            try{
                await using var scope=scopes.CreateAsyncScope();
                var db=scope.ServiceProvider.GetRequiredService<WorkDb>();
                var zone=config["WorkspaceZone"]??"Africa/Addis_Ababa";
                var today=DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow,zone));
                var current=today.AddDays(-(((int)today.DayOfWeek+6)%7));
                var start=current.AddDays(-7);
                // One immutable snapshot per team and completed week, safe across replicas.
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO "WeeklyBriefs" ("Id","TeamId","Monday","Generated","Completed","Logged","Open",
                      "Overdue","Risks","Pending","Labor","Other","Conflicts")
                    SELECT gen_random_uuid(), t."Id", {start}, now(),
                      (SELECT count(*) FROM (
                         SELECT c."TicketId",min(c."At" AT TIME ZONE {zone})::date AS finished
                         FROM "Changes" c JOIN "Tickets" k ON k."Id"=c."TicketId"
                         WHERE k."TeamId"=t."Id" AND c."Snapshot"::jsonb->>'status'='Done' GROUP BY c."TicketId"
                       ) d WHERE finished>={start} AND finished<{current}),
                      (SELECT coalesce(sum(l."Minutes"),0) FROM "WorkLogs" l JOIN "Members" m ON m."Id"=l."MemberId"
                        WHERE m."TeamId"=t."Id" AND l."Day">={start} AND l."Day"<{current}),
                      (SELECT count(*) FROM "Tickets" k WHERE k."TeamId"=t."Id" AND k."Status"<>'Done'),
                      (SELECT count(*) FROM "Tickets" k WHERE k."TeamId"=t."Id" AND k."Status"<>'Done' AND k."Due"<{today}),
                      (SELECT count(*) FROM "Deliveries" r WHERE r."TeamId"=t."Id" AND r."Kind"='Risk' AND r."State"<>'Resolved'),
                      (SELECT count(*) FROM "Expenses" e WHERE e."TeamId"=t."Id" AND e."State"='Submitted' AND e."VoidReason" IS NULL),
                      (SELECT coalesce(sum(c."Cost"),0) FROM "Charges" c WHERE c."TeamId"=t."Id"),
                      (SELECT coalesce(sum(e."Amount"),0) FROM "Expenses" e WHERE e."TeamId"=t."Id" AND e."State"='Approved' AND e."VoidReason" IS NULL),
                      (SELECT count(*) FROM (
                        SELECT r."MemberId" FROM "Reservations" r JOIN "Allocations" a ON a."MemberId"=r."MemberId" AND a."Monday"=r."Monday"
                        WHERE r."TeamId"=t."Id" AND r."Monday"={current} AND r."Minutes">0
                        GROUP BY r."MemberId",a."Minutes" HAVING count(*)>1 AND sum(r."Minutes")>a."Minutes"
                      ) conflicts)
                    FROM "Teams" t WHERE NOT EXISTS (SELECT 1 FROM "WeeklyBriefs" w WHERE w."TeamId"=t."Id" AND w."Monday"={start})
                    ON CONFLICT ("TeamId","Monday") DO NOTHING
                    """,token);
            }catch(Exception ex) when(!token.IsCancellationRequested){
                logger.LogError(ex,"Weekly report generation failed");
            }
            await Task.Delay(TimeSpan.FromMinutes(15),token);
        }
    }
}
