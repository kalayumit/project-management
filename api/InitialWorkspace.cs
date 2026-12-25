using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

[DbContext(typeof(WorkDb))]
[Migration("20261225000100_InitialWorkspace")]
public sealed class InitialWorkspace : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("""
            CREATE TABLE workspaces (
                id uuid PRIMARY KEY,
                name text NOT NULL CHECK (length(trim(name)) > 0)
            )
            """);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable("workspaces");
}
