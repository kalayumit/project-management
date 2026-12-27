using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

public static partial class WorkApi
{
    static bool Lead(Member m) => m.Role is "Admin" or "Lead";

    public static void Map(WebApplication app, string? issuer)
    {
        var api = app.MapGroup("/api").RequireAuthorization();
        api.AddEndpointFilter(async (ctx, next) =>
        {
            var http = ctx.HttpContext;
            if (http.Request.Method != "GET" && http.Request.Headers["X-Work"] != "1")
                return Results.BadRequest();
            var subject = http.User.FindFirst("sub")?.Value;
            if (subject == null || issuer == null) return Results.Unauthorized();
            var db = http.RequestServices.GetRequiredService<WorkDb>();
            var mine = await db.Members.Where(m => m.Active && m.Issuer == issuer && m.Subject == subject).ToArrayAsync();
            if (mine.Length == 0) return Results.StatusCode(403);
            http.Items["mine"] = mine;
            return await next(ctx);
        });
        api.MapPost("/workspace", SaveWorkspace);
        api.MapPost("/profile", SaveProfile);
        api.MapPost("/dashboard", SaveDashboard);
        GovernanceRoutes(api);
        Collaboration(api);
        api.MapPost("/planning/cards", SaveCard);
        api.MapPost("/planning/order", SaveOrder);
        api.MapPost("/meetings", SaveMeeting);
        api.MapPost("/objectives", SaveObjective);
        api.MapPost("/structure", SaveStructure);
        api.MapPost("/quarters", ReviewQuarter);
        api.MapPost("/budgets", SaveBudget);
        api.MapPost("/sheets", ChangeSheet);
        api.MapPost("/controls", SaveControl);
        api.MapPost("/brief-subscriptions", SubscribeBrief);
        api.MapPost("/knowledge", SavePage);
        api.MapPost("/kits", SaveKit);
        api.MapPost("/kits/create", LaunchKit);
        MapDiscussions(api);
        MapPlans(api);
        MapExtensions(api);
        MapEffort(api);
        api.MapPost("/delivery", SaveDelivery);
        api.MapGet("/teams/{id:guid}/metrics", SprintMetrics);
        api.MapGet("/tickets/{id:guid}/code", async Task<IResult> (Guid id, WorkDb db, HttpContext ctx) =>
        {
            if (await Access(id, db, ctx) == null) return Results.NotFound();
            return Results.Ok(await db.CodeLinks.Where(l=>l.TicketId==id).OrderByDescending(l=>l.At).ToListAsync());
        });
        app.MapPost("/hooks/github", ReceiveGitHub)
            .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(5_242_880));
        api.MapPost("/members/{id:guid}/access", ChangeAccess);
        api.MapPost("/teams", async Task<IResult> (Team team, WorkDb db, HttpContext ctx) =>
        {
            var admin = Mine(ctx).FirstOrDefault(m => m.Role == "Admin" &&
                db.Teams.Any(t => t.Id == m.TeamId && t.Workspace == team.Workspace));
            if (admin == null) return Results.StatusCode(403);
            if (string.IsNullOrWhiteSpace(team.Name)) return Results.BadRequest();
            var created = team with { Id = Guid.NewGuid() };
            await using var tx = await db.Database.BeginTransactionAsync();
            await LockTeam(db, admin.TeamId);
            admin = await CurrentActor(db, ctx, admin.TeamId);
            if (admin == null || admin.Role != "Admin") return Results.StatusCode(403);
            db.Teams.Add(created);
            await db.SaveChangesAsync();
            var creator=admin with { Id = Guid.NewGuid(), TeamId = created.Id };
            db.Members.Add(creator);
            Audit(db,creator,"Team created",created.Id,created.Name);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Results.Ok(created);
        });
        api.MapPost("/members", async Task<IResult> (Member member, WorkDb db, HttpContext ctx) =>
        {
            if (!Mine(ctx).Any(m => m.Role == "Admin" && m.TeamId == member.TeamId)) return Results.StatusCode(403);
            if (string.IsNullOrWhiteSpace(member.Subject) || string.IsNullOrWhiteSpace(member.Name)
                || member.Role is not ("Lead" or "Viewer" or "Member")) return Results.BadRequest();
            await using var tx = await db.Database.BeginTransactionAsync();
            await LockTeam(db, member.TeamId);
            var actor = await CurrentActor(db, ctx, member.TeamId);
            if (actor == null || actor.Role != "Admin") return Results.StatusCode(403);
            if (await db.Members.AnyAsync(m => m.TeamId == member.TeamId && m.Issuer == issuer
                && m.Subject == member.Subject)) return Results.Conflict();
            var created = member with { CanDelivery=false, CanLog=true, CanComment=true, CanComplete=true, Active = true, Id = Guid.NewGuid(), Issuer = issuer! };
            db.Members.Add(created);
            Audit(db,actor,"Member added",created.Id,created.Role);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Results.Ok(created.Id);
        });
        app.MapPost("/api/logout", async Task<IResult> (HttpContext ctx) =>
        {
            if (ctx.Request.Headers["X-Work"] != "1") return Results.BadRequest();
            await ctx.SignOutAsync("Cookies");
            return Results.Ok();
        }).RequireAuthorization();
        api.MapGet("/work", async (WorkDb db, HttpContext ctx) =>
        {
            db.ChangeTracker.QueryTrackingBehavior=QueryTrackingBehavior.NoTracking;
            var mine = Mine(ctx);
            var subjectId = mine[0].Subject;
            var ids = mine.Select(m => m.TeamId).ToArray();
            var leadIds=mine.Where(Lead).Select(m=>m.TeamId).ToArray();
            var teamMembers=await db.Members.Where(m=>ids.Contains(m.TeamId))
                .Select(m=>new {m.Id,m.TeamId,m.Name,m.Role,m.Active,m.CanLog,m.CanComplete,m.CanComment,m.CanDelivery}).ToListAsync();
            var visibleMembers=teamMembers.Select(m=>m.Id).ToHashSet();
            var visibleAreas=await db.Areas.Where(a=>a.Teams.Any(id=>ids.Contains(id))).ToListAsync();
            var myIds=mine.Select(m=>m.Id).ToArray();
            var adminIds=mine.Where(m=>m.Role=="Admin").Select(m=>m.TeamId).ToArray();
            var workspaces=await db.Workspaces.Where(w=>db.Teams.Any(t=>t.Workspace==w.Id && ids.Contains(t.Id)))
                .OrderBy(w=>w.Name).ToListAsync();
            var editable=await db.Workspaces.Where(w=>db.Teams.Any(t=>t.Workspace==w.Id && adminIds.Contains(t.Id)) &&
                !db.Teams.Any(t=>t.Workspace==w.Id && !adminIds.Contains(t.Id))).Select(w=>w.Id).ToListAsync();
            return Results.Ok(new {
                workspaces,editable,
                departments=await db.Departments.Where(d=>editable.Contains(d.Workspace) ||
                    db.Placements.Any(p=>p.DepartmentId==d.Id && ids.Contains(p.Id))).ToListAsync(),
                placements=await db.Placements.Where(p=>ids.Contains(p.Id)).ToListAsync(),
                quarters=await db.QuarterReviews.Where(r=>ids.Contains(r.TeamId)).OrderByDescending(r=>r.At).ToListAsync(),
                dashboard=await db.DashboardSettings.Where(x=>x.Issuer==issuer && x.Subject==subjectId)
                    .Select(x=>new{x.Queues,x.Links,x.Deadlines,x.Days,x.Revision}).SingleOrDefaultAsync(),
                personal=await db.Profiles.Where(p=>p.Issuer==issuer && p.Subject==subjectId)
                    .Select(p=>new {p.Name,p.JobTitle,p.Theme,p.Language,p.Landing,p.Compact,p.Revision}).SingleOrDefaultAsync(),
                today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow,
                    app.Configuration["WorkspaceZone"] ?? "Africa/Addis_Ababa")),
                workflows=await db.Workflows.Where(x=>ids.Contains(x.Id)).ToListAsync(),
                mailReady=!string.IsNullOrWhiteSpace(app.Configuration["Mail:Host"]) &&
                    string.Equals(ctx.User.FindFirst("email_verified")?.Value,"true",StringComparison.OrdinalIgnoreCase) &&
                    System.Net.Mail.MailAddress.TryCreate(ctx.User.FindFirst("email")?.Value,out _),
                preferences=await db.Preferences.Where(x=>db.Members.Any(m=>m.Id==x.Id && m.Active && m.Subject==subjectId && m.Issuer==issuer))
                    .Select(x=>new{x.Id,x.Assignment,x.Mention,x.Reminder,x.Days}).ToListAsync(),
                deliveries = await db.Deliveries.Where(x=>ids.Contains(x.TeamId)).ToListAsync(),
                fields = await db.Fields.Where(x=>ids.Contains(x.TeamId)).ToListAsync(),
                rules = await db.Rules.Where(x=>ids.Contains(x.Id)).ToListAsync(),
                views = await db.Views.Where(v=>v.Issuer==issuer && v.Subject==subjectId)
                    .OrderBy(v=>v.Name).Select(v=>new {v.Id,v.Name,v.Filters}).ToListAsync(),
                allocations = await db.Allocations.Where(a => db.Members.Any(m =>
                    m.Id == a.MemberId && ids.Contains(m.TeamId))).ToListAsync(),
                logs = await db.WorkLogs.Where(l => db.Tickets.Any(t =>
                    t.Id == l.TicketId && ids.Contains(t.TeamId))).ToListAsync(),
                subscriptions=await db.BriefSubscriptions.Where(s=>myIds.Contains(s.Id)&&s.Enabled).Select(s=>s.Id).ToListAsync(),
                pools=await ResourcePools(db,leadIds),
                posts=await db.ProjectPosts.Where(p=>ids.Contains(p.TeamId)).OrderBy(p=>p.At).ToListAsync(),
                threadSettings=await db.ThreadSettings.Where(s=>myIds.Contains(s.Id)).ToListAsync(),
                notices=await db.ThreadNotices.Where(n=>myIds.Contains(n.MemberId)).OrderBy(n=>n.Day).ToListAsync(),
                pages=await db.KnowledgePages.Where(p=>ids.Contains(p.TeamId)&&
                    !db.KnowledgePages.Any(v=>v.PageId==p.PageId&&v.Revision>p.Revision))
                    .OrderByDescending(p=>p.At).ToListAsync(),
                kits=await db.ProjectKits.Where(k=>leadIds.Contains(k.TeamId)).OrderBy(k=>k.Name).ToListAsync(),
                briefs=await db.WeeklyBriefs.Where(x=>leadIds.Contains(x.TeamId)).OrderByDescending(x=>x.Monday).ToListAsync(),
                forecasts=await db.Forecasts.Where(x=>leadIds.Contains(x.TeamId)).ToListAsync(),
                expenses=await db.Expenses.Where(x=>leadIds.Contains(x.TeamId)).OrderByDescending(x=>x.Day).ToListAsync(),
                reservations=await db.Reservations.Where(x=>leadIds.Contains(x.TeamId)).ToListAsync(),
                budgets=await db.Budgets.Where(b=>leadIds.Contains(b.TeamId)).ToListAsync(),
                charges=await db.Charges.Where(c=>leadIds.Contains(c.TeamId)).ToListAsync(),
                sheets=await db.Sheets.Where(s=>leadIds.Contains(s.TeamId)||myIds.Contains(s.MemberId)).ToListAsync(),
                objectives=await ScoredObjectives(db,ids),
                meetings=await db.Meetings.Where(x=>ids.Contains(x.TeamId)).OrderBy(x=>x.Day).ToListAsync(),
                actionLinks=await db.ActionLinks.Where(x=>ids.Contains(x.TeamId)).ToListAsync(),
                utcToday=DateOnly.FromDateTime(DateTime.UtcNow),
                throughput=await Throughput(db,ids),
                cards = await db.PlanningCards.Where(c=>ids.Contains(c.TeamId)).OrderBy(c=>c.Name).ToListAsync(),
                plans = await db.Plans.Where(p => ids.Contains(p.TeamId)).OrderBy(p => p.Start).ToListAsync(),
                policies = await db.Policies.Where(p => ids.Contains(p.Id)).ToListAsync(),
                alerts = await db.Alerts.Where(a => !a.Seen && db.Members.Any(m =>
                    m.Active && m.Id == a.Recipient && m.Subject == subjectId && m.Issuer == issuer &&
                    db.Tickets.Any(t => t.Id == a.TicketId && t.TeamId == m.TeamId)))
                    .OrderByDescending(a => a.At).ToListAsync(),
                mine = mine.Select(m => m.Id),
                teams = await db.Teams.Where(t => ids.Contains(t.Id)).ToListAsync(),
                members=teamMembers,
                editableProducts=visibleAreas.Where(a=>a.Kind=="Product"&&!a.Archived&&a.Teams.Length>0&&a.Teams.All(t=>leadIds.Contains(t))).Select(a=>a.Id),
                areas = visibleAreas
                    .Select(a => a with { Teams = a.Teams.Intersect(ids).ToArray(), LeadId=a.LeadId is Guid owner&&visibleMembers.Contains(owner)?owner:null }),
                tickets = await db.Tickets.Where(t => ids.Contains(t.TeamId)).ToListAsync()
            });
        });
        api.MapPost("/products/{id:guid}", UpdateProduct);
        api.MapPost("/projects/{id:guid}", UpdateProject);
        api.MapGet("/projects/{id:guid}/{team:guid}", ProjectFeed);
        api.MapPost("/areas", async Task<IResult> (Area a, WorkDb db, HttpContext ctx) =>
        {
            if (a.Kind is not ("Product" or "Project") || string.IsNullOrWhiteSpace(a.Name)
                || a.Teams is not { Length: > 0 } || a.Name.Length > 160) return Results.BadRequest();
            if (a.Teams.Except(Mine(ctx).Where(Lead).Select(m => m.TeamId)).Any()) return Results.StatusCode(403);
            if (await db.Teams.Where(t => a.Teams.Contains(t.Id)).Select(t => t.Workspace).Distinct().CountAsync() != 1)
                return Results.BadRequest();
            await using var projectTx=await db.Database.BeginTransactionAsync();
            foreach(var teamId in a.Teams.Distinct().Order()){
                await LockTeam(db,teamId);
                var creator=await CurrentActor(db,ctx,teamId);
                if(creator==null||!Lead(creator))return Results.StatusCode(403);
            }
            if(!await ValidProjectDetails(db,a))return Results.BadRequest();
            if (a.ProductId != null)
            {
                var parent = await db.Areas.FindAsync(a.ProductId);
                if (a.Kind != "Project" || parent is not { Kind: "Product", Archived: false }
                    || a.Teams.Except(parent.Teams).Any()) return Results.BadRequest();
            }
            var area = a with { Contributors=null, ProjectRevision=0, Id = Guid.NewGuid(), Name=a.Name.Trim(), Description=a.Description?.Trim(), Archived = false, Teams = a.Teams.Distinct().ToArray() };
            db.Areas.Add(area);
            foreach(var team in area.Teams)
                Audit(db,Mine(ctx).Single(m=>m.TeamId==team),area.Kind+" created",area.Id,area.Name);
            await db.SaveChangesAsync();
            await projectTx.CommitAsync();
            return Results.Ok(area);
        });
        api.MapPost("/areas/{id:guid}/archive", async Task<IResult> (Guid id, WorkDb db, HttpContext ctx) =>
        {
            var area = await db.Areas.FindAsync(id);
            if (area == null || area.Teams.Except(Mine(ctx).Where(Lead).Select(m => m.TeamId)).Any())
                return Results.NotFound();
            await using var archiveTx=await db.Database.BeginTransactionAsync();
            foreach(var idTeam in area.Teams.Order()){
                await LockTeam(db,idTeam);
                var manager=await CurrentActor(db,ctx,idTeam);
                if(manager==null||!Lead(manager))return Results.StatusCode(403);
            }
            foreach(var team in area.Teams)
                Audit(db,Mine(ctx).Single(m=>m.TeamId==team),area.Kind+" archived",area.Id,area.Name);
            db.Entry(area).CurrentValues.SetValues(area with { Archived = true });
            await db.SaveChangesAsync();
            await archiveTx.CommitAsync();
            return Results.NoContent();
        });
        api.MapPost("/tickets", Save);
        api.MapGet("/tickets/{id:guid}/history", async Task<IResult> (Guid id, WorkDb db, HttpContext ctx) =>
        {
            var ticket = await db.Tickets.FindAsync(id);
            if (ticket == null || !Mine(ctx).Any(m => m.TeamId == ticket.TeamId)) return Results.NotFound();
            return Results.Ok(await db.Changes.Where(c => c.TicketId == id).OrderBy(c => c.Revision).ToListAsync());
        });
    }

    // Re-read the authenticated membership after acquiring the same lock as ChangeAccess.
    // The request filter may have loaded an older tracked entity before the lock.
    static Task<Member?> CurrentActor(WorkDb db,HttpContext ctx,Guid team)
    {
        var identity=Mine(ctx).Single(m=>m.TeamId==team);
        return db.Members.AsNoTracking().SingleOrDefaultAsync(m=>m.Id==identity.Id &&
            m.Active && m.TeamId==team && m.Issuer==identity.Issuer && m.Subject==identity.Subject);
    }

    static Member[] Mine(HttpContext ctx) => (Member[])ctx.Items["mine"]!;

    static async Task<IResult> Save(Ticket input, WorkDb db, HttpContext ctx)
    {
        var actor = Mine(ctx).SingleOrDefault(m => m.TeamId == input.TeamId);
        if (actor == null || actor.Role == "Viewer") return Results.StatusCode(403);
        await using var tx = await db.Database.BeginTransactionAsync();
        await LockTeam(db, input.TeamId);
        actor=await CurrentActor(db,ctx,input.TeamId);
        if(actor==null||actor.Role=="Viewer")return Results.StatusCode(403);
        var area = await db.Areas.FromSqlInterpolated(
            $"""SELECT * FROM "Areas" WHERE "Id" = {input.AreaId} FOR UPDATE""").SingleOrDefaultAsync();
        if (area == null || !area.Teams.Contains(input.TeamId)) return Results.NotFound();
        if (area.Archived || await db.Areas.AnyAsync(a => a.Id == area.ProductId && a.Archived))
            return Results.Conflict();
        var old = input.Id == Guid.Empty ? null : await db.Tickets.FindAsync(input.Id);
        if (input.Id != Guid.Empty && (old == null || old.TeamId != input.TeamId || old.AreaId != input.AreaId))
            return Results.NotFound();
        if (!Lead(actor) && (old?.Assignee != actor.Id || input.Assignee != actor.Id)) return Results.StatusCode(403);
        if (input.Revision != (old?.Revision ?? 0)) return Results.Conflict();
        if (string.IsNullOrWhiteSpace(input.Title) || input.Title.Length > 200 || input.Description == null
            || input.Kind is not ("Task" or "Bug") || input.Priority is not ("Low" or "Normal" or "High" or "Urgent")
            || input.Status is not ("Backlog" or "To Do" or "In Progress" or "In Review" or "Testing" or "Done")
            || (input.Assignee == null && input.Status != "Backlog")) return Results.BadRequest();
        if (input.Assignee != null && !await db.Members.AnyAsync(m => m.Active && m.Id == input.Assignee
            && m.TeamId == input.TeamId && m.Role != "Viewer")) return Results.BadRequest();
        if (input.EstimateMinutes is < 1 or > 1000000 || input.StartDate > input.Due)
            return Results.BadRequest();
        if(input.ReleaseId != old?.ReleaseId && !Lead(actor)) return Results.StatusCode(403);
        if(input.ReleaseId is Guid release && !await db.Deliveries.AnyAsync(d=>d.Id==release &&
            d.Kind=="Release" && d.TeamId==input.TeamId && d.AreaId==input.AreaId &&
            (d.State!="Released" || input.Status=="Done"))) return Results.BadRequest();
        if (!await ValidPlan(db, actor, input, old)) return Results.BadRequest();
        if(input.Status=="Done" && old?.Status!="Done" && !actor.CanComplete)return Results.StatusCode(403);
        if (!Flow.Valid(old?.Status, input, await db.Policies.FindAsync(input.TeamId), await db.Workflows.FindAsync(input.TeamId)))
            return Results.BadRequest();
        input = input with {
            Blocker = string.IsNullOrWhiteSpace(input.Blocker) ? null : input.Blocker.Trim(),
            BlockedAt = string.IsNullOrWhiteSpace(input.Blocker) ? null : old?.BlockedAt ?? DateTimeOffset.UtcNow,
            Reason = old?.Status == input.Status ? null : input.Reason
        };
        if(!await CheckLinks(db,input,old,actor))
            return Results.BadRequest("Check dependencies, repeat interval and custom fields. Finish prerequisites before closing.");
        var rules=await db.Rules.FindAsync(input.TeamId);
        if(rules?.RequireChecklist==true && input.Status=="Done" && old?.Status!="Done" &&
            System.Text.RegularExpressions.Regex.IsMatch(input.Description,@"(?m)^[ \t]*- \[ \][ \t]+\S"))
            return Results.BadRequest("Complete the checklist before closing this task.");
        input=input with { PreviousId=old?.PreviousId };
        if(rules?.HighBugs==true && input.Kind=="Bug" && input.Priority is "Normal" or "Low")
            input=input with { Priority="High" };
        if(rules?.UrgentBlocked==true && input.Blocker!=null)
            input=input with { Priority="Urgent" };
        var ticket = input with { Id = old?.Id ?? Guid.NewGuid(), Revision = input.Revision + 1 };
        var previousStatus=old?.Status;
        var previousOwner=old?.Assignee;
        if (old == null) db.Tickets.Add(ticket);
        else db.Entry(old).CurrentValues.SetValues(ticket);
        // Flush the ticket before its dependent audit row, within the same transaction.
        await db.SaveChangesAsync();
        if (ticket.Assignee is Guid recipient && recipient != previousOwner)
            db.Alerts.Add(new Alert(Guid.NewGuid(), recipient, ticket.Id, "Assigned", DateTimeOffset.UtcNow, false));
        db.Changes.Add(new Change(Guid.NewGuid(), ticket.Id, actor.Id, DateTimeOffset.UtcNow,
            ticket.Revision, JsonSerializer.Serialize(ticket, JsonSerializerOptions.Web)));
        await db.SaveChangesAsync();
        var recurring=ticket.Status=="Done" && previousStatus!="Done" && ticket.RepeatDays!=null;
        if(recurring) await SpawnNext(db,ticket,actor);
        await tx.CommitAsync();
        if (ticket.Assignee is Guid assigned && (assigned != previousOwner || recurring))
            await Notify(ctx, db, assigned);
        return Results.Ok(ticket);
    }
}
