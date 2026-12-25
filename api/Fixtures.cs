using Microsoft.EntityFrameworkCore;

public static class Fixtures
{
    public static async Task Seed(WorkDb db)
    {
        if (await db.Teams.AnyAsync()) return;
        var workspace = Guid.NewGuid();
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO workspaces VALUES ({workspace}, 'Pilot')");
        foreach (var name in new[] { "Alpha", "Beta", "Other" })
        {
            var team = new Team(Guid.NewGuid(), workspace, name);
            db.Teams.Add(team);
            await db.SaveChangesAsync();
            void Add(string subject, string role) => db.Members.Add(
                new Member(Guid.NewGuid(), team.Id, "fixture", subject, subject, role));
            if (name == "Other") Add("outside", "Lead");
            else
            {
                Add("lead", "Admin");
                Add("developer", "Member");
                Add("reader", "Viewer");
            }
            await db.SaveChangesAsync();
        }
    }
}
