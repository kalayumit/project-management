using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

public record Policy(Guid Id, bool AllowReopen, bool AllowDirectApproval);
public record Note(Guid Id, Guid TicketId, Guid Author, DateTimeOffset At,
    string Body, Guid? Mention, string? Filename, byte[]? Data);
public record Alert(Guid Id, Guid Recipient, Guid TicketId, string Kind, DateTimeOffset At, bool Seen);

[DbContext(typeof(WorkDb))]
[Migration("20261225000300_Coordination")]
public sealed class Coordination : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        ALTER TABLE "Tickets" ADD "Blocker" text, ADD "BlockedAt" timestamptz, ADD "Reason" text;
        CREATE TABLE "Policies" ("Id" uuid PRIMARY KEY REFERENCES "Teams",
          "AllowReopen" boolean NOT NULL, "AllowDirectApproval" boolean NOT NULL);
        CREATE TABLE "Notes" ("Id" uuid PRIMARY KEY, "TicketId" uuid NOT NULL REFERENCES "Tickets",
          "Author" uuid NOT NULL REFERENCES "Members", "At" timestamptz NOT NULL,
          "Body" text NOT NULL, "Mention" uuid REFERENCES "Members", "Filename" text, "Data" bytea);
        CREATE INDEX ON "Notes" ("TicketId","At");
        CREATE TABLE "Alerts" ("Id" uuid PRIMARY KEY, "Recipient" uuid NOT NULL REFERENCES "Members",
          "TicketId" uuid NOT NULL REFERENCES "Tickets", "Kind" text NOT NULL,
          "At" timestamptz NOT NULL, "Seen" boolean NOT NULL);
        CREATE INDEX ON "Alerts" ("Recipient","Seen");
        """);
    protected override void Down(MigrationBuilder m) => m.Sql("""
        DROP TABLE "Alerts","Notes","Policies";
        ALTER TABLE "Tickets" DROP "Blocker", DROP "BlockedAt", DROP "Reason";
        """);
}

public static class Flow
{
    public static bool Valid(string? from, Ticket to, Policy? policy, Workflow? flow)
    {
        if (to.Blocker?.Length > 500 || to.Reason?.Length > 500 ||
            (to.Status == "Done" && !string.IsNullOrWhiteSpace(to.Blocker))) return false;
        if (from == to.Status) return true;
        if(flow!=null){
            if(from==null)return to.Status=="Backlog" || (to.Status=="To Do" && flow.Edges.Contains("Backlog>To Do") && !flow.Reasons.Contains("Backlog>To Do"));
            var edge=from+">"+to.Status;
            return flow.Edges.Contains(edge) && (!flow.Reasons.Contains(edge)||!string.IsNullOrWhiteSpace(to.Reason));
        }
        return (from, to.Status) switch
        {
            (null, "Backlog" or "To Do") => true,
            ("Backlog", "To Do") or ("To Do", "In Progress" or "Backlog") or
            ("In Progress", "In Review") or ("In Review", "Testing") or ("Testing", "Done") => true,
            ("In Review" or "Testing", "In Progress") => !string.IsNullOrWhiteSpace(to.Reason),
            ("Done", "In Progress") => policy?.AllowReopen == true && !string.IsNullOrWhiteSpace(to.Reason),
            ("In Review", "Done") => policy?.AllowDirectApproval == true,
            _ => false
        };
    }
}
