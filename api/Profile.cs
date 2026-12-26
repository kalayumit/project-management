using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

public record UserProfile(Guid Id, string Issuer, string Subject, string Name, string JobTitle,
    string Theme, string Language, string Landing, bool Compact, int Revision);
public record ProfileInput(string Name, string JobTitle, string Theme, string Language, string Landing, bool Compact, int Revision);

[DbContext(typeof(WorkDb))]
[Migration("20261226000200_PersonalProfiles")]
public sealed class PersonalProfiles : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        CREATE TABLE "Profiles" ("Id" uuid PRIMARY KEY, "Issuer" text NOT NULL, "Subject" text NOT NULL,
          "Name" text NOT NULL, "JobTitle" text NOT NULL, "Theme" text NOT NULL,
          "Language" text NOT NULL, "Landing" text NOT NULL, "Compact" boolean NOT NULL,
          "Revision" integer NOT NULL, UNIQUE ("Issuer","Subject"));
        """);
    protected override void Down(MigrationBuilder m) => m.DropTable("Profiles");
}

public static partial class WorkApi
{
    static async Task<IResult> SaveProfile(ProfileInput p, WorkDb db, HttpContext ctx)
    {
        if (string.IsNullOrWhiteSpace(p.Name) || p.Name.Length > 80 || p.JobTitle == null ||
            p.JobTitle.Length > 100 || p.Theme is not ("Light" or "Dark" or "System") ||
            p.Language is not ("en" or "am") ||
            p.Landing is not ("Workspace" or "Dashboard" or "My Tasks" or "Board" or "Portfolio" or "Calendar"))
            return Results.BadRequest();
        var me = Mine(ctx)[0];
        var count = await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "Profiles" ("Id","Issuer","Subject","Name","JobTitle","Theme","Language","Landing","Compact","Revision")
            SELECT {Guid.NewGuid()},{me.Issuer},{me.Subject},{p.Name.Trim()},{p.JobTitle.Trim()},
                {p.Theme},{p.Language},{p.Landing},{p.Compact},1
            WHERE {p.Revision}=0 OR EXISTS (SELECT 1 FROM "Profiles" WHERE "Issuer"={me.Issuer} AND "Subject"={me.Subject})
            ON CONFLICT ("Issuer","Subject") DO UPDATE SET
              "Name"=EXCLUDED."Name","JobTitle"=EXCLUDED."JobTitle","Theme"=EXCLUDED."Theme",
              "Language"=EXCLUDED."Language","Landing"=EXCLUDED."Landing","Compact"=EXCLUDED."Compact",
              "Revision"="Profiles"."Revision"+1 WHERE "Profiles"."Revision"={p.Revision}
            """);
        return count==1 ? Results.NoContent() : Results.Conflict();
    }
}
