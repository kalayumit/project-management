using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

public sealed class WorkDb(DbContextOptions<WorkDb> options) : DbContext(options)
{
    public DbSet<FieldSpec> Fields => Set<FieldSpec>();
    public DbSet<Rules> Rules => Set<Rules>();
    public DbSet<PersonalView> Views => Set<PersonalView>();
    public DbSet<SprintClose> SprintCloses => Set<SprintClose>();
    public DbSet<Delivery> Deliveries => Set<Delivery>();
    public DbSet<CodeLink> CodeLinks => Set<CodeLink>();
    public DbSet<Workflow> Workflows => Set<Workflow>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<Preference> Preferences => Set<Preference>();
    public DbSet<Receipt> Receipts => Set<Receipt>();
    public DbSet<Workspace> Workspaces => Set<Workspace>();
    public DbSet<DashboardSetting> DashboardSettings => Set<DashboardSetting>();
    public DbSet<UserProfile> Profiles => Set<UserProfile>();
    public DbSet<PlanningCard> PlanningCards => Set<PlanningCard>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<TeamPlacement> Placements => Set<TeamPlacement>();
    public DbSet<QuarterReview> QuarterReviews => Set<QuarterReview>();
    public DbSet<LaborBudget> Budgets => Set<LaborBudget>();
    public DbSet<TimeSheet> Sheets => Set<TimeSheet>();
    public DbSet<LaborCharge> Charges => Set<LaborCharge>();
    public DbSet<BriefSubscription> BriefSubscriptions => Set<BriefSubscription>();
    public DbSet<PageAsset> PageAssets => Set<PageAsset>();
    public DbSet<ProjectPost> ProjectPosts => Set<ProjectPost>();
    public DbSet<ThreadSetting> ThreadSettings => Set<ThreadSetting>();
    public DbSet<ThreadNotice> ThreadNotices => Set<ThreadNotice>();
    public DbSet<KnowledgePage> KnowledgePages => Set<KnowledgePage>();
    public DbSet<ProjectKit> ProjectKits => Set<ProjectKit>();
    public DbSet<WeeklyBrief> WeeklyBriefs => Set<WeeklyBrief>();
    public DbSet<ProjectForecast> Forecasts => Set<ProjectForecast>();
    public DbSet<ProjectExpense> Expenses => Set<ProjectExpense>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Objective> Objectives => Set<Objective>();
    public DbSet<Meeting> Meetings => Set<Meeting>();
    public DbSet<ActionLink> ActionLinks => Set<ActionLink>();
    public DbSet<Plan> Plans => Set<Plan>();
    protected override void OnModelCreating(ModelBuilder model) =>
        model.Entity<Allocation>().HasKey(a => new { a.MemberId, a.Monday });
    public DbSet<WorkLog> WorkLogs => Set<WorkLog>();
    public DbSet<Allocation> Allocations => Set<Allocation>();
    public DbSet<Note> Notes => Set<Note>();
    public DbSet<Alert> Alerts => Set<Alert>();
    public DbSet<Policy> Policies => Set<Policy>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<Member> Members => Set<Member>();
    public DbSet<Area> Areas => Set<Area>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Change> Changes => Set<Change>();
}

public record Team(Guid Id, Guid Workspace, string Name);
public record Member(Guid Id, Guid TeamId, string Issuer, string Subject, string Name, string Role)
{
    public bool CanComment { get; init; } = true;
    public bool CanLog { get; init; } = true;
    public bool CanComplete { get; init; } = true;
    public bool CanDelivery { get; init; }
    public bool Active { get; init; } = true;
}
public record Area(Guid Id, string Kind, string Name, Guid? ProductId, Guid[] Teams, bool Archived,
    string? Description=null, DateOnly? StartDate=null, DateOnly? TargetDate=null, Guid? LeadId=null, Guid[]? Contributors=null, int ProjectRevision=0);
public record Ticket(Guid Id, Guid AreaId, Guid TeamId, string Kind, string Title,
    string Description, string Priority, string Status, Guid? Assignee, DateOnly? Due, int Revision,
    string? Blocker, DateTimeOffset? BlockedAt, string? Reason, Guid? ParentId, Guid? SprintId, Guid? MilestoneId, int Rank, DateOnly? StartDate, int? EstimateMinutes,
    Guid[]? Requires, int? RepeatDays, string? Extras)
{
    public Guid? ReleaseId { get; init; }
    public Guid? PreviousId { get; init; }
}
public record Change(Guid Id, Guid TicketId, Guid Actor, DateTimeOffset At, int Revision, string Snapshot);

[DbContext(typeof(WorkDb))]
[Migration("20261225000200_TeamWork")]
public sealed class TeamWork : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        CREATE TABLE "Teams" ("Id" uuid PRIMARY KEY, "Workspace" uuid NOT NULL REFERENCES workspaces, "Name" text NOT NULL);
        CREATE TABLE "Members" ("Id" uuid PRIMARY KEY, "TeamId" uuid NOT NULL REFERENCES "Teams",
          "Issuer" text NOT NULL, "Subject" text NOT NULL, "Name" text NOT NULL,
          "Role" text NOT NULL CHECK ("Role" IN ('Lead','Member','Viewer','Admin')),
          UNIQUE ("TeamId","Issuer","Subject"), UNIQUE ("TeamId","Id"));
        CREATE TABLE "Areas" ("Id" uuid PRIMARY KEY, "Kind" text NOT NULL, "Name" text NOT NULL,
          "ProductId" uuid REFERENCES "Areas", "Teams" uuid[] NOT NULL, "Archived" boolean NOT NULL);
        CREATE TABLE "Tickets" ("Id" uuid PRIMARY KEY, "AreaId" uuid NOT NULL REFERENCES "Areas",
          "TeamId" uuid NOT NULL REFERENCES "Teams", "Kind" text NOT NULL, "Title" text NOT NULL,
          "Description" text NOT NULL, "Priority" text NOT NULL, "Status" text NOT NULL,
          "Assignee" uuid, "Due" date, "Revision" integer NOT NULL,
          FOREIGN KEY ("TeamId","Assignee") REFERENCES "Members" ("TeamId","Id"));
        CREATE TABLE "Changes" ("Id" uuid PRIMARY KEY, "TicketId" uuid NOT NULL REFERENCES "Tickets",
          "Actor" uuid NOT NULL REFERENCES "Members", "At" timestamptz NOT NULL,
          "Revision" integer NOT NULL, "Snapshot" text NOT NULL, UNIQUE ("TicketId","Revision"));
        """);
    protected override void Down(MigrationBuilder m) =>
        m.Sql("""DROP TABLE "Changes","Tickets","Areas","Members","Teams" """);
}
