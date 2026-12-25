using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<WorkDb>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Work")));
var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<WorkDb>().Database.MigrateAsync();
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/health/live", () => Results.Ok());
app.MapGet("/health/ready", async (WorkDb db, CancellationToken token) =>
{
    try
    {
        await db.Database.ExecuteSqlRawAsync("SELECT 1 FROM workspaces LIMIT 1", token);
        return Results.Ok(new { status = "ready" });
    }
    catch (System.Data.Common.DbException)
    {
        return Results.StatusCode(503);
    }
});
app.Run();

public sealed class WorkDb(DbContextOptions<WorkDb> options) : DbContext(options) { }
