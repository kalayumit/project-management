using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

public static partial class WorkApi
{
    static async Task<IResult> ReceiveGitHub(HttpRequest request, WorkDb db, IConfiguration config, IWebHostEnvironment env)
    {
        var secret=config["GitHub:Secret"];
        var repo=config["GitHub:Repository"];
        if (string.IsNullOrWhiteSpace(secret) || repo==null ||
            !Regex.IsMatch(repo,@"^[a-zA-Z0-9_.-]+/[a-zA-Z0-9_.-]+$")) return Results.NotFound();
        using var bytes=new MemoryStream();
        await request.Body.CopyToAsync(bytes);
        var digest=HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret),bytes.ToArray());
        var expected=Encoding.ASCII.GetBytes("sha256="+Convert.ToHexStringLower(digest));
        var signature=request.Headers["X-Hub-Signature-256"].ToString();
        if(!CryptographicOperations.FixedTimeEquals(expected,Encoding.ASCII.GetBytes(signature)))
            return Results.Unauthorized();
        if(!Guid.TryParse(config["GitHub:TeamId"],out var team))
        {
            if(!env.IsEnvironment("IntegrationTest"))return Results.NotFound();
            team=await db.Teams.Where(t=>t.Name=="Alpha").Select(t=>t.Id).SingleAsync();
        }
        var changes=new Dictionary<(Guid id,string url),(string title,string state,DateTimeOffset at)>();
        void Link(string text,string url,string state,DateTimeOffset at)
        {
            var title=text.Split('\n',2)[0];
            foreach(Match match in Regex.Matches(text,@"\bPM:([a-fA-F0-9-]{36})\b"))
                if(Guid.TryParseExact(match.Groups[1].Value,"D",out var id))
                    changes[(id,url)]=(title.Length>200?title[..200]:title,state,at);
        }
        try
        {
            using var doc=JsonDocument.Parse(bytes.ToArray());
            var root=doc.RootElement;
            if(root.GetProperty("repository").GetProperty("full_name").GetString()!=repo) return Results.StatusCode(403);
            var prefix="https://github.com/"+repo;
            switch(request.Headers["X-GitHub-Event"].ToString())
            {
                case "push":
                    foreach(var c in root.GetProperty("commits").EnumerateArray())
                    {
                        var sha=c.GetProperty("id").GetString();
                        if(sha==null || !Regex.IsMatch(sha,"^[a-f0-9]{40}$"))return Results.BadRequest();
                        Link(c.GetProperty("message").GetString()??"",prefix+"/commit/"+sha,
                            "Committed",c.GetProperty("timestamp").GetDateTimeOffset().ToUniversalTime());
                    }
                    break;
                case "pull_request":
                    var pr=root.GetProperty("pull_request");
                    var number=pr.GetProperty("number").GetInt32();
                    var state=pr.GetProperty("merged").GetBoolean()?"Merged":
                        pr.GetProperty("state").GetString()=="open"?"Open":"Closed";
                    Link(pr.GetProperty("title").GetString()+"\n"+pr.GetProperty("body").GetString(),
                        prefix+"/pull/"+number,state,pr.GetProperty("updated_at").GetDateTimeOffset().ToUniversalTime());
                    break;
                default:return Results.NoContent();
            }
        }
        catch(Exception ex) when(ex is JsonException or InvalidOperationException or KeyNotFoundException or FormatException)
        {return Results.BadRequest();}
        if(changes.Count>500)return Results.BadRequest();
        var ids=changes.Keys.Select(x=>x.id).Distinct().ToArray();
        var visible=await db.Tickets.Where(t=>t.TeamId==team && ids.Contains(t.Id)).Select(t=>t.Id).ToListAsync();
        await using var tx=await db.Database.BeginTransactionAsync();
        foreach(var (key,value) in changes)
        {
            if(!visible.Contains(key.id))continue;
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "CodeLinks" VALUES ({Guid.NewGuid()},{key.id},{key.url},{value.title},{value.state},{value.at})
                ON CONFLICT ("TicketId","Url") DO UPDATE SET "State"=EXCLUDED."State",
                  "At"=EXCLUDED."At","Title"=EXCLUDED."Title" WHERE "CodeLinks"."At"<EXCLUDED."At"
                """);
        }
        await tx.CommitAsync();
        return Results.NoContent();
    }
}
