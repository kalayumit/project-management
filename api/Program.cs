using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<WorkDb>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Work")));
var test = builder.Environment.IsEnvironment("IntegrationTest");
var demo=builder.Environment.IsEnvironment("LocalDemo") && builder.Configuration["DemoEnabled"]=="true";
if(demo && new Npgsql.NpgsqlConnectionStringBuilder(builder.Configuration.GetConnectionString("Work")).Database!="work_demo")
    throw new InvalidOperationException("LocalDemo requires the isolated work_demo database.");
var auth = builder.Services.AddAuthentication("Cookies").AddCookie(options =>
{
    if(demo)options.Cookie.Name="Work.LocalDemo";
    if(!test&&!demo)options.Cookie.SecurePolicy=CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = false;
    options.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = 401; return Task.CompletedTask; };
});
var issuer = builder.Configuration["Oidc:Authority"];
if (!test && issuer != null)
    auth.AddOpenIdConnect("oidc", options =>
    {
        options.Authority = issuer;
        options.RequireHttpsMetadata = !demo;
        options.ClientId = builder.Configuration["Oidc:ClientId"]!;
        options.ClientSecret = builder.Configuration["Oidc:ClientSecret"];
        options.Scope.Add("email");
        options.ResponseType = "code";
        options.UsePkce = true;
        options.MapInboundClaims = false;
    });
builder.Services.AddAuthorization();
if (!args.Contains("--migrate-only") && !string.IsNullOrWhiteSpace(builder.Configuration["Mail:Host"]))
    builder.Services.AddHostedService<EmailWorker>();
builder.Services.AddSignalR();
builder.Services.AddSingleton<Microsoft.AspNetCore.SignalR.IUserIdProvider, SubjectProvider>();
builder.Services.AddHostedService<WeeklyBriefWorker>();
var app = builder.Build();

var migrateOnly = args.Contains("--migrate-only");
if (migrateOnly || !builder.Configuration.GetValue<bool>("SkipMigrations"))
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<WorkDb>().Database.MigrateAsync();
}

if (migrateOnly) return;
app.Use(async (ctx,next)=>{
    var headers=ctx.Response.Headers;
    headers["X-Content-Type-Options"]="nosniff";
    headers["Referrer-Policy"]="same-origin";
    headers["X-Frame-Options"]="DENY";
    if(ctx.Request.Path.StartsWithSegments("/api")||ctx.Request.Path.StartsWithSegments("/live"))
        headers.CacheControl="private, no-store";
    await next();
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/health/live", () => Results.Ok());
app.MapGet("/health/ready", async (WorkDb db, CancellationToken token) =>
{
    try
    {
        await db.Database.ExecuteSqlRawAsync("SELECT 1 FROM workspaces LIMIT 1", token);
        if((await db.Database.GetPendingMigrationsAsync(token)).Any())return Results.StatusCode(503);
        await db.KnowledgePages.AsNoTracking().Select(p=>p.AssetId).Take(1).ToListAsync(token);
        await db.DashboardSettings.AsNoTracking().Select(p=>p.Revision).Take(1).ToListAsync(token);
        await db.Rules.AsNoTracking().Select(p=>new {p.ReleaseApproval,p.ResetChecklist,p.RequireChecklist}).Take(1).ToListAsync(token);
        await db.Deliveries.AsNoTracking().Select(d=>new {d.ReadyBy,d.ApprovedBy,d.ReviewRequired}).Take(1).ToListAsync(token);
        return Results.Ok(new { status = "ready" });
    }
    catch (System.Data.Common.DbException)
    {
        return Results.StatusCode(503);
    }
});
app.UseAuthentication();
app.UseAuthorization();
if(demo)
{
    using var scope=app.Services.CreateScope();
    await Demo.Seed(scope.ServiceProvider.GetRequiredService<WorkDb>());
    if (issuer != null)
        app.MapGet("/login", () => Results.Challenge(new AuthenticationProperties { RedirectUri = "/" }, new[] { "oidc" }));
    else
        app.MapGet("/login", () => Results.Problem("Configure OIDC before signing in.", statusCode: 503));
    app.MapGet("/demo/accounts",()=>Demo.Accounts);
    app.MapPost("/demo/signin/{id}",async Task<IResult>(string id,HttpContext ctx)=>{
        if(ctx.Request.Headers["X-Work"]!="1"||!Demo.Accounts.Any(a=>a.Id==id))return Results.BadRequest();
        var user=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim("sub",id)},"Cookies"));
        await ctx.SignInAsync("Cookies",user);
        return Results.NoContent();
    });
}
else if (test)
{
    using var scope = app.Services.CreateScope();
    await Fixtures.Seed(scope.ServiceProvider.GetRequiredService<WorkDb>());
    app.MapPost("/test/{id}", async (string id, HttpContext ctx) =>
    {
        if (!ctx.Request.Headers.ContainsKey("X-Work")) return Results.BadRequest();
        var identity = new ClaimsIdentity(new[] { new Claim("sub", id), new Claim("email", "demo@example.invalid"), new Claim("email_verified","true") }, "Cookies");
        await ctx.SignInAsync("Cookies", new ClaimsPrincipal(identity));
        return Results.Ok();
    });
}
else if (issuer != null)
    app.MapGet("/login", () => Results.Challenge(new AuthenticationProperties { RedirectUri = "/" }, new[] { "oidc" }));
else
    app.MapGet("/login", () => Results.Problem("Configure OIDC before signing in.", statusCode: 503));

WorkApi.Map(app, test ? "fixture" : demo ? "local-demo" : issuer);
app.MapHub<InboxHub>("/live/inbox", options => options.CloseOnAuthenticationExpiration = true)
    .RequireAuthorization();
app.Run();

