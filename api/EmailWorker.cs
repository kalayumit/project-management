using Microsoft.EntityFrameworkCore;
using System.Net.Mail;
using System.Net;

public sealed class EmailWorker(IServiceScopeFactory scopes,IConfiguration config,
    IWebHostEnvironment env, ILogger<EmailWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        while(!stop.IsCancellationRequested)
        {
            try { await Process(stop); }
            catch(Exception ex) when(!stop.IsCancellationRequested)
            { logger.LogWarning("Email scan failed ({Type})",ex.GetType().Name); }
            await Task.Delay(TimeSpan.FromSeconds(env.IsEnvironment("IntegrationTest")?2:60),stop);
        }
    }

    async Task Process(CancellationToken stop)
    {
        using var scope=scopes.CreateScope();
        var db=scope.ServiceProvider.GetRequiredService<WorkDb>();
        var today=DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(
            DateTime.UtcNow,config["WorkspaceZone"]??"Africa/Addis_Ababa"));
        var subscriptions=await (from s in db.BriefSubscriptions join m in db.Members on s.Id equals m.Id
            where s.Enabled&&m.Active&&(m.Role=="Admin"||m.Role=="Lead")
            select new {s,m.TeamId}).AsNoTracking().ToListAsync(stop);
        foreach(var user in subscriptions){
            var brief=await db.WeeklyBriefs.Where(b=>b.TeamId==user.TeamId)
                .OrderByDescending(b=>b.Monday).FirstOrDefaultAsync(stop);
            if(brief==null)continue;
            var key=$"weekly:{user.s.Id:N}:{brief.Id:N}";
            if(await db.Receipts.AnyAsync(r=>r.Id==key,stop))continue;
            await using var tx=await db.Database.BeginTransactionAsync(stop);
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({key}))",stop);
            if(await db.Receipts.AnyAsync(r=>r.Id==key,stop)||
                !await db.BriefSubscriptions.AnyAsync(s=>s.Id==user.s.Id&&s.Enabled&&s.Email==user.s.Email,stop)||
                !await db.Members.AnyAsync(m=>m.Id==user.s.Id&&m.Active&&m.TeamId==user.TeamId&&
                    (m.Role=="Lead"||m.Role=="Admin"),stop))continue;
            var name=await db.Teams.Where(t=>t.Id==user.TeamId).Select(t=>t.Name).SingleAsync(stop);
            var body=$"""
                {name} · {brief.Monday:yyyy-MM-dd} – {brief.Monday.AddDays(6):yyyy-MM-dd}
                First completions {brief.Completed} · Logged hours {brief.Logged/60m:0.##}
                Snapshot {brief.Generated:u}
                Open {brief.Open} · Overdue {brief.Overdue} · Risks {brief.Risks}
                Pending expenses {brief.Pending} · Staffing conflicts {brief.Conflicts}
                Cumulative approved costs ETB {brief.Labor+brief.Other:0.00}
                {config["Mail:AppUrl"]}
                """;
            await Deliver(db,user.s.Email,key,"Weekly executive report",body,stop);
            await tx.CommitAsync(stop);
        }
        var users=await (from p in db.Preferences join m in db.Members on p.Id equals m.Id
                         where m.Active && p.Email!=null select new {p,m.TeamId}).ToListAsync(stop);
        foreach(var user in users)
        {
            var p=user.p;
            var tasks=db.Tickets.Where(t=>t.TeamId==user.TeamId);
            var alerts=await db.Alerts.Where(a=>a.Recipient==p.Id && a.At>=p.Since &&
                ((p.Assignment && a.Kind=="Assigned") || (p.Mention && a.Kind=="Mentioned")) &&
                !db.Receipts.Any(r=>r.Id==a.Id.ToString()) &&
                tasks.Any(t=>t.Id==a.TicketId && (a.Kind!="Assigned" || t.Assignee==p.Id))).ToListAsync(stop);
            foreach(var a in alerts)await Send(db,p,a.Id.ToString(),a.Kind,stop);
            if(!p.Reminder)continue;
            var until=today.AddDays(p.Days);
            var due=await tasks.Where(t=>t.Assignee==p.Id && t.Status!="Done" && t.Due>=today && t.Due<=until &&
                !db.Areas.Any(a=>a.Id==t.AreaId && (a.Archived || db.Areas.Any(b=>b.Id==a.ProductId && b.Archived))))
                .ToListAsync(stop);
            foreach(var t in due)
                await Send(db,p,$"{p.Id}:{t.Id}:{t.Due:yyyyMMdd}","Deadline reminder",stop,t.Id,t.Due);
        }
    }

    async Task Send(WorkDb db,Preference p,string key,string kind,CancellationToken stop,
        Guid? taskId=null,DateOnly? due=null)
    {
        await using var tx=await db.Database.BeginTransactionAsync(stop);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({key}))",stop);
        if(await db.Receipts.AnyAsync(r=>r.Id==key,stop) ||
            !await db.Members.AnyAsync(m=>m.Id==p.Id && m.Active,stop) ||
            !await db.Preferences.AnyAsync(x=>x.Id==p.Id && x.Since==p.Since && x.Email==p.Email,stop))return;
        if(taskId.HasValue && !await db.Tickets.AnyAsync(t=>t.Id==taskId && t.Assignee==p.Id &&
            t.Due==due && t.Status!="Done" && db.Members.Any(m=>m.Id==p.Id && m.TeamId==t.TeamId) &&
            !db.Areas.Any(a=>a.Id==t.AreaId && (a.Archived || db.Areas.Any(b=>b.Id==a.ProductId && b.Archived))),stop))return;
        var prefix=due.HasValue?$"A task assigned to you is due on {due:yyyy-MM-dd}. ":"";
        await Deliver(db,p.Email!,key,kind,prefix+"Open Project Management to review your tasks and inbox. "+config["Mail:AppUrl"],stop);
        await tx.CommitAsync(stop);
    }

    async Task Deliver(WorkDb db,string address,string key,string kind,string body,CancellationToken stop)
    {
        using var client=new SmtpClient(config["Mail:Host"]!,config.GetValue("Mail:Port",587)){
            EnableSsl=!env.IsEnvironment("IntegrationTest")
        };
        if(!string.IsNullOrEmpty(config["Mail:User"]))
            client.Credentials=new NetworkCredential(config["Mail:User"],config["Mail:Password"]);
        try
        {
            using var message=new MailMessage(config["Mail:From"]!,address,"Project Management · "+kind,body);
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(stop);
            timeout.CancelAfter(TimeSpan.FromSeconds(20));
            await client.SendMailAsync(message,timeout.Token);
            db.Receipts.Add(new Receipt(key,DateTimeOffset.UtcNow));
            await db.SaveChangesAsync(stop);
        }
        catch(SmtpException){logger.LogWarning("SMTP rejected or deferred an email. Retrying on the next scan.");}
    }
}
