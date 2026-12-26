using Microsoft.EntityFrameworkCore;
using System.Text.Json;

public static class Demo
{
    public record Account(string Id,string Name,string Role);
    public static readonly Account[] Accounts=[
        new("admin","Selam Tesfaye","Admin"),new("lead","Dawit Alemu","Lead"),
        new("developer","Meron Hailu","Member"),new("reviewer","Yonas Bekele","Viewer")];

    public static async Task Seed(WorkDb db)
    {
        await using var tx=await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("LOCK TABLE workspaces IN EXCLUSIVE MODE");
        if(await db.Workspaces.AnyAsync())
        {
            if(await db.Members.AnyAsync(m=>m.Issuer!="local-demo"))
                throw new InvalidOperationException("Unexpected data in demo database.");
            return;
        }
        var today=DateOnly.FromDateTime(DateTime.UtcNow.AddHours(3));
        var monday=today.AddDays(-(((int)today.DayOfWeek+6)%7));
        var workspace=new Workspace {Id=Guid.NewGuid(),Name="Software Delivery",Organization="Farka Technology · Demo",
            Contact="delivery@example.invalid",Landing="Dashboard"};
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();
        string[] teams=["Document Services","Learning Platforms","Data Engineering"];
        string[] products=["Seneda","CPD Learning","Institutional BI"];
        string[] projects=["Correspondence rollout","Course enrollment","Academic reporting"];
        string[][] titles=[
            ["Index incoming letters","Capture dispatch history","Validate document numbering","Review approval routing","Update archive filters","Publish scanning guide","Import department directory","Correct search ranking"],
            ["Add certificate preview","Check credit balances","Build enrollment summary","Review quiz scoring","Test offline lessons","Publish new catalog","Reconcile course completions","Improve mobile navigation"],
            ["Map academic indicators","Verify enrollment counts","Build faculty breakdown","Review export permissions","Test attendance totals","Publish reporting glossary","Sync the student roster","Correct semester filters"]
        ];
        string[] stages=["Backlog","To Do","In Progress","In Review","Testing","Done","In Progress","Done"];
        for(int i=0;i<3;i++)
        {
            var team=new Team(Guid.NewGuid(),workspace.Id,teams[i]);
            db.Teams.Add(team);
            await db.SaveChangesAsync();
            var members=Accounts.Where(a=>a.Id!="developer" || i<2)
                .Select(a=>new Member(Guid.NewGuid(),team.Id,"local-demo",a.Id,a.Name,a.Role)).ToList();
            var specialist=new Member(Guid.NewGuid(),team.Id,"local-demo","specialist"+i,
                new[]{"Sara Abebe","Abel Kebede","Hana Getachew"}[i],"Member");
            members.Add(specialist);
            db.Members.AddRange(members);
            var product=new Area(Guid.NewGuid(),"Product",products[i],null,[team.Id],false);
            db.Areas.Add(product);
            await db.SaveChangesAsync();
            var project=new Area(Guid.NewGuid(),"Project",projects[i],product.Id,[team.Id],false);
            db.Areas.Add(project);
            var sprint=new Plan(Guid.NewGuid(),team.Id,"Sprint",teams[i]+" · Sprint 4",monday.AddDays(-7),monday.AddDays(6),false);
            var milestone=new Plan(Guid.NewGuid(),team.Id,"Milestone","Pilot review",monday.AddDays(6),monday.AddDays(6),false);
            db.Plans.AddRange(sprint,milestone);
            await db.SaveChangesAsync();
            var lead=members.Single(m=>m.Role=="Lead");
            var shared=members.First(m=>m.Role=="Member");
            var release=new Delivery(Guid.NewGuid(),team.Id,project.Id,"Release","1.4.0","Planned","Medium",lead.Id,monday.AddDays(6),"Internal pilot",1);
            db.Deliveries.AddRange(release,new Delivery(Guid.NewGuid(),team.Id,project.Id,"Risk","Source data approval","Open","High",
                lead.Id,today.AddDays(2),"Confirm the test dataset with the product owner.",1));
            foreach(var m in members.Where(m=>m.Role=="Member"))
                db.Allocations.Add(new Allocation(m.Id,monday,m.Subject=="developer"?960:1800));
            await db.SaveChangesAsync();
            for(int j=0;j<8;j++)
            {
                var assignee=j%2==0?shared:specialist;
                var due=today.AddDays(new[]{7,2,0,1,-1,-2,-2,3}[j]);
                var at=DateTimeOffset.UtcNow.AddDays(-4).AddMinutes(j);
                var ticket=new Ticket(Guid.NewGuid(),j<2?product.Id:project.Id,team.Id,j==7?"Bug":"Task",
                    titles[i][j],"Verify the change with the pilot team and attach the acceptance evidence.",
                    j==6?"Urgent":j==2?"High":"Normal",stages[j],j==0?null:assignee.Id,due,1,
                    j==6?"Waiting for approved sample data":null,j==6?at:null,null,null,j==0?null:sprint.Id,
                    milestone.Id,(j+1)*10,due.AddDays(-5),120+j*60,null,null,null){ReleaseId=j<2?null:release.Id};
                db.Tickets.Add(ticket);
                await db.SaveChangesAsync();
                db.Changes.Add(new Change(Guid.NewGuid(),ticket.Id,lead.Id,at,1,JsonSerializer.Serialize(ticket,JsonSerializerOptions.Web)));
                if(j==2){
                    db.Alerts.Add(new Alert(Guid.NewGuid(),assignee.Id,ticket.Id,"Assigned",at,false));
                    db.WorkLogs.Add(new WorkLog(Guid.NewGuid(),ticket.Id,assignee.Id,today,45));
                    db.Notes.Add(new Note(Guid.NewGuid(),ticket.Id,lead.Id,at,"Please check this with QA before review.",null,null,null));
                }
            }
            await db.SaveChangesAsync();
        }
        await tx.CommitAsync();
    }
}
