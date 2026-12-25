using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

public sealed class SubjectProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) => connection.User?.FindFirst("sub")?.Value;
}

public sealed class InboxHub : Hub { }

public static partial class WorkApi
{
    // Alerts are already durable. The client also reconciles periodically.
    static async Task Notify(HttpContext ctx, WorkDb db, Guid id)
    {
        try
        {
            var subject = await db.Members.Where(m => m.Id == id && m.Active)
                .Select(m => m.Subject).SingleOrDefaultAsync();
            if (subject == null) return;
            var hub = ctx.RequestServices.GetRequiredService<IHubContext<InboxHub>>();
            await hub.Clients.User(subject).SendAsync("InboxChanged");
        }
        catch (Exception ex)
        {
            ctx.RequestServices.GetRequiredService<ILogger<InboxHub>>()
                .LogWarning(ex, "Inbox refresh deferred to polling");
        }
    }
}
