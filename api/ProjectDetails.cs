using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

[DbContext(typeof(WorkDb))]
[Migration("20261227000400_ProjectDetails")]
public sealed class ProjectDetails : Migration
{
    protected override void Up(MigrationBuilder m)=>m.Sql("""
        ALTER TABLE "Areas" ADD "Description" text, ADD "StartDate" date, ADD "TargetDate" date,
          ADD "LeadId" uuid REFERENCES "Members" ("Id"),
          ADD CONSTRAINT "ProjectDates" CHECK ("TargetDate" >= "StartDate");
        """);
    protected override void Down(MigrationBuilder m)=>m.Sql("""
        ALTER TABLE "Areas" DROP CONSTRAINT "ProjectDates", DROP COLUMN "Description",
          DROP COLUMN "StartDate", DROP COLUMN "TargetDate", DROP COLUMN "LeadId";
        """);
}

public static partial class WorkApi
{
    static async Task<bool> ValidProjectDetails(WorkDb db,Area area)
    {
        if(area.Kind!="Project")return area.Description==null&&area.StartDate==null&&area.TargetDate==null&&area.LeadId==null;
        if(area.Description?.Length>2000 || area.TargetDate<area.StartDate)return false;
        if(area.LeadId is not Guid lead)return true;
        return area.Teams.Length==1 && await db.Members.AnyAsync(m=>m.Id==lead&&m.TeamId==area.Teams[0]&&m.Active&&m.Role!="Viewer");
    }
}
