using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using System.ComponentModel.DataAnnotations.Schema;

[Table("workspaces")]
public sealed class Workspace
{
    [Column("id")] public Guid Id { get; set; }
    [Column("name")] public string Name { get; set; } = "";
    public string Organization { get; set; } = "";
    public string Contact { get; set; } = "";
    public string Accent { get; set; } = "Teal";
    public string Landing { get; set; } = "My Tasks";
    public string Priority { get; set; } = "Normal";
    public int Revision { get; set; }
}

[DbContext(typeof(WorkDb))]
[Migration("20261226000100_WorkspaceProfile")]
public sealed class WorkspaceProfile : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        ALTER TABLE workspaces ADD "Organization" text NOT NULL DEFAULT '',
          ADD "Contact" text NOT NULL DEFAULT '', ADD "Accent" text NOT NULL DEFAULT 'Teal',
          ADD "Landing" text NOT NULL DEFAULT 'My Tasks', ADD "Priority" text NOT NULL DEFAULT 'Normal',
          ADD "Revision" int NOT NULL DEFAULT 0;
        """);
    protected override void Down(MigrationBuilder m) => m.Sql("""
        ALTER TABLE workspaces DROP "Organization", DROP "Contact", DROP "Accent",
          DROP "Landing", DROP "Priority", DROP "Revision";
        """);
}

public static partial class WorkApi
{
    static async Task<IResult> SaveWorkspace(Workspace input, WorkDb db, HttpContext ctx)
    {
        var admins=Mine(ctx).Where(m=>m.Role=="Admin").ToArray();
        var teams=await db.Teams.Where(t=>t.Workspace==input.Id).Select(t=>t.Id).ToListAsync();
        if(teams.Count==0 || teams.Except(admins.Select(m=>m.TeamId)).Any())return Results.StatusCode(403);
        if(string.IsNullOrWhiteSpace(input.Name)||input.Name.Length>80||
           string.IsNullOrWhiteSpace(input.Organization)||input.Organization.Length>100||
           input.Contact==null||input.Contact.Length>160||
           (input.Contact.Length>0 && !System.Net.Mail.MailAddress.TryCreate(input.Contact,out _))||
           input.Accent is not ("Teal" or "Indigo" or "Ocean")||
           input.Landing is not ("Dashboard" or "My Tasks" or "Portfolio" or "Board")||
           input.Priority is not ("Low" or "Normal" or "High" or "Urgent"))return Results.BadRequest();
        await using var tx=await db.Database.BeginTransactionAsync();
        var current=await db.Set<Workspace>().FromSqlInterpolated(
            $"SELECT * FROM workspaces WHERE id={input.Id} FOR UPDATE").SingleAsync();
        if(current.Revision!=input.Revision)return Results.Conflict();
        input.Name=input.Name.Trim();
        input.Organization=input.Organization.Trim();
        input.Revision++;
        db.Entry(current).CurrentValues.SetValues(input);
        foreach(var actor in admins.Where(m=>teams.Contains(m.TeamId)))
            Audit(db,actor,"Workspace settings updated",input.Id,$"Revision {input.Revision}");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.Ok(input);
    }
}
