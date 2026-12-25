using Microsoft.EntityFrameworkCore;

public static partial class WorkApi
{
    static async Task<Member?> Access(Guid id, WorkDb db, HttpContext ctx)
    {
        var ticket = await db.Tickets.FindAsync(id);
        return Mine(ctx).FirstOrDefault(m => m.TeamId == ticket?.TeamId);
    }

    static void Collaboration(RouteGroupBuilder api)
    {
        api.MapPost("/policy", async Task<IResult> (Policy policy, WorkDb db, HttpContext ctx) =>
        {
            if (!Mine(ctx).Any(m => m.TeamId == policy.Id && Lead(m))) return Results.StatusCode(403);
            await using var tx=await db.Database.BeginTransactionAsync();
            await LockTeam(db,policy.Id);
            if(await db.Workflows.AnyAsync(w=>w.Id==policy.Id))return Results.Conflict();
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "Policies" VALUES ({policy.Id},{policy.AllowReopen},{policy.AllowDirectApproval})
                ON CONFLICT ("Id") DO UPDATE SET "AllowReopen" = EXCLUDED."AllowReopen",
                "AllowDirectApproval" = EXCLUDED."AllowDirectApproval"
                """);
            Audit(db,Mine(ctx).Single(m=>m.TeamId==policy.Id),"Policy changed",policy.Id,
                $"Reopen {policy.AllowReopen}, direct approval {policy.AllowDirectApproval}");
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Results.NoContent();
        });
        api.MapPost("/alerts/{id:guid}/read", async Task<IResult> (Guid id, WorkDb db, HttpContext ctx) =>
        {
            var alert = await db.Alerts.FindAsync(id);
            if (alert == null || (await Access(alert.TicketId, db, ctx))?.Id != alert.Recipient)
                return Results.NotFound();
            db.Entry(alert).CurrentValues.SetValues(alert with { Seen = true });
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
        api.MapGet("/tickets/{id:guid}/notes", async Task<IResult> (Guid id, WorkDb db, HttpContext ctx) =>
        {
            if (await Access(id, db, ctx) == null) return Results.NotFound();
            return Results.Ok(await db.Notes.Where(n => n.TicketId == id).OrderBy(n => n.At)
                .Select(n => new { n.Id, n.Author, n.At, n.Body, n.Mention, n.Filename }).ToListAsync());
        });
        api.MapGet("/files/{id:guid}", async Task<IResult> (Guid id, WorkDb db, HttpContext ctx) =>
        {
            var ticketId = await db.Notes.Where(n => n.Id == id).Select(n => n.TicketId).SingleOrDefaultAsync();
            if (await Access(ticketId, db, ctx) == null) return Results.NotFound();
            var note = await db.Notes.FindAsync(id);
            if (note?.Data == null) return Results.NotFound();
            ctx.Response.Headers.CacheControl = "private, no-store";
            ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
            return Results.File(note.Data, "application/octet-stream", note.Filename);
        });
        api.MapPost("/tickets/{id:guid}/notes", AddNote);
    }

    static async Task<IResult> AddNote(Guid id, Note note, WorkDb db, HttpContext ctx)
    {
        var actor = await Access(id, db, ctx);
        if (actor == null) return Results.NotFound();
        if (actor.Role == "Viewer" || !actor.CanComment) return Results.StatusCode(403);
        if (note.Id == Guid.Empty || string.IsNullOrWhiteSpace(note.Body) || note.Body.Length > 4000
            || note.Data?.Length > 2097152 || (note.Data == null) != (note.Filename == null)
            || (note.Filename != null && (string.IsNullOrWhiteSpace(note.Filename) || note.Filename.Length > 128
                || note.Filename.Any(c => char.IsControl(c) || c == '/' || c == '\\'))))
            return Results.BadRequest();
        if (note.Mention != null && !await db.Members.AnyAsync(m => m.Active && m.Id == note.Mention && m.TeamId == actor.TeamId))
            return Results.BadRequest();
        await using var tx = await db.Database.BeginTransactionAsync();
        var ticket = await db.Tickets.FindAsync(id);
        var area = await db.Areas.SingleAsync(a => a.Id == ticket!.AreaId);
        if (area.Archived || await db.Areas.AnyAsync(a => a.Id == area.ProductId && a.Archived))
            return Results.Conflict();
        var at = DateTimeOffset.UtcNow;
        var added = await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "Notes" VALUES ({note.Id},{id},{actor.Id},{at},{note.Body},{note.Mention},{note.Filename},{note.Data})
            ON CONFLICT ("Id") DO NOTHING
            """);
        if (added == 0)
        {
            var prior = await db.Notes.FindAsync(note.Id);
            return prior?.Author == actor.Id && prior.TicketId == id && prior.Body == note.Body
                && prior.Mention == note.Mention && prior.Filename == note.Filename
                && (prior.Data ?? []).SequenceEqual(note.Data ?? []) ? Results.NoContent() : Results.Conflict();
        }
        if (note.Mention is Guid recipient)
            db.Alerts.Add(new Alert(Guid.NewGuid(), recipient, id, "Mentioned", at, false));
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        if (note.Mention is Guid mentioned) await Notify(ctx, db, mentioned);
        return Results.NoContent();
    }
}
