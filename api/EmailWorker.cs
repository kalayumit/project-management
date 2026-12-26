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
                await Send(db,p,$"{p.Id}:{t.Id}:{t.Due:yyyyMMdd}","Deadline reminder",stop);
        }
    }

    async Task Send(WorkDb db,Preference p,string key,string kind,CancellationToken stop)
    {
        if(await db.Receipts.AnyAsync(r=>r.Id==key,stop) ||
            !await db.Members.AnyAsync(m=>m.Id==p.Id && m.Active,stop) ||
            !await db.Preferences.AnyAsync(x=>x.Id==p.Id && x.Since==p.Since && x.Email==p.Email,stop))return;
        using var client=new SmtpClient(config["Mail:Host"]!,config.GetValue("Mail:Port",587)){
            EnableSsl=!env.IsEnvironment("IntegrationTest")
        };
        if(!string.IsNullOrEmpty(config["Mail:User"]))
            client.Credentials=new NetworkCredential(config["Mail:User"],config["Mail:Password"]);
        try
        {
            using var message=new MailMessage(config["Mail:From"]!,p.Email!,
                "Project Management · "+kind,
                "Open Project Management to review your tasks and inbox. "+config["Mail:AppUrl"]);
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(stop);
            timeout.CancelAfter(TimeSpan.FromSeconds(20));
            await client.SendMailAsync(message,timeout.Token);
            db.Receipts.Add(new Receipt(key,DateTimeOffset.UtcNow));
            await db.SaveChangesAsync(stop);
        }
        catch(SmtpException){logger.LogWarning("SMTP rejected or deferred an email. Retrying on the next scan.");}
    }
}
