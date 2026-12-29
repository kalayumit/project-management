# Project Management System

## Local demonstration

Run `docker compose -f compose.demo.yaml up --build -d` from the repository root, then visit [localhost:8090](http://localhost:8090). The local demo uses a development-only Keycloak realm for SSO; no external identity provider is required. Sign in to the app with `local-admin` / `local-dev-password`. The Keycloak admin console is at [localhost:8091](http://localhost:8091) (`local-admin` / `local-admin-only`). These credentials are for local development only.

[Demo walkthrough and reset instructions](docs/demo.md)

## Implementation plan for the internal pilot

[Candidate package and release checklist](docs/pilot-candidate.md) · [Updated feature and gap assessment](docs/pilot-audit.md)

[First session for administrators, leads, contributors and viewers](docs/onboarding.md)

[Run the development environment and review architecture decisions](docs/foundation.md)

[Team workspace setup and integration tests](docs/pilot.md)

[Planning, reporting and release checklist](docs/release.md)

[Pilot deployment and user acceptance tests](docs/uat.md)

**Pilot decision pending.** Read the [implementation audit](docs/pilot-audit.md) and [deployment and acceptance checklist](docs/uat.md). Internal identity, staging recovery and both teams’ acceptance remain open.

[Objectives and reviews](docs/objectives.md) · [Labor costs and weekly reporting](docs/labor-costs.md) · [Project knowledge and templates](docs/project-knowledge.md)

Our first users are software teams working across several products and projects. A developer should see all their assignments in one place. A lead should be able to identify overdue, blocked and unassigned work without collecting separate team reports.

### First end-to-end demonstration

A lead assigns a product bug and a separate project task to the same developer. Both appear in My Tasks. The developer flags the bug as blocked and records why. The lead sees the reason, clears the blocker and sends the fix through review and QA. The history shows who changed each item and when. A member of an unrelated team cannot see either item.

## Delivery backlog

Work in order unless a dependency indicates otherwise. Each row is a proposed pull request with a testable outcome.

### M0 · Pilot preparation and engineering setup

- [ ] **PM-01 · Product owner and team leads** — Select two pilot teams with a shared contributor. Walk through one bug and one project task. Record current reporting time, ownership gaps and the stages used by QA. Confirm the demonstration above with both teams.
- [ ] **PM-02 · Engineering lead** — Record the stack, hosting, identity provider and deployment process in a short architecture decision. Evaluate a modular web application with a relational database first. Confirm whether internal sign-in is available. Document the rationale and local development prerequisites.
- [x] **PM-03 · Engineering** — After PM-02, scaffold the web application, database migrations, health check and CI. A clean checkout starts with documented commands and sample configuration. CI builds, applies migrations to an empty database and runs a smoke test.

### M1 · Assign and find work

- [ ] **PM-04 · Access and teams** — After PM-01 and PM-03, implement sign-in, workspace membership, teams and scoped roles. Seed two teams, a shared developer and an unrelated user. Verify that direct requests for inaccessible records fail.
- [x] **PM-05 · Products and projects** — Allow leads to create a product, a project under a product and a standalone project. Link each to one or more teams. Archiving preserves existing work and prevents new assignments.
- [x] **PM-06 · Tasks** — Create, edit and assign tasks and bugs with a stable key, description, priority, status and optional due date. Allow unassigned backlog items. Reject assignments outside the responsible team. Save each change and its history together.
- [x] **PM-07 · My Tasks** — List the signed-in member’s accessible assignments across teams. Filter by product, project, priority and due date. Reassignment removes the item from the former assignee’s list. Run the assignment portion of the demonstration.

### M2 · Coordinate delivery

- [x] **PM-08 · Workflow and board** — After PM-07, implement the transitions below in the service and expose them in list and Kanban views. Refreshing either view preserves changes. Reject stale edits with a reload prompt.
- [x] **PM-09 · Collaboration** — After PM-06, add comments, mentions, private attachments and in-app assignment alerts. Check access on download and notification delivery. Retrying an event must not duplicate alerts.
- [x] **PM-10 · Planning** — After PM-08, add subtasks, ranked team backlogs, milestones and optional sprints. Closing a sprint moves unfinished work to the backlog or next sprint without losing history. Teams can continue using the board without sprints.
- [x] **PM-11 · Lead reporting** — After PM-08, show open, blocked, overdue and unassigned work by team, product and project. Each count opens the matching list. Verify counts with shared contributors and product-linked projects.

### M3 · Internal release

- [ ] **PM-12 · QA and operations** — After PM-09 through PM-11, run the full demonstration in staging. Test revoked access, invalid transitions, concurrent edits and reporting totals. Restore a backup in isolation and rehearse rollback. Record results and remaining defects.
- [ ] **PM-13 · Product owner** — Pilot with both teams for one delivery cycle. Import or enter active tasks once, reconcile totals with leads and record feedback. Expand only after leads accept the workflow, totals reconcile and critical defects are resolved.

## Proposed operating rules

| Decision | Pilot behavior |
| --- | --- |
| Scope | Each task belongs directly to one product or one project. A linked project contributes to its product totals once. |
| Ownership | One responsible team and at most one assignee per task. Require an assignee before work starts. |
| Access | Workspace admins manage membership. Leads manage assigned scopes. Members update assigned work and collaborate in accessible scopes. Viewers have read-only access. Apply scope checks to searches, exports and reports. |
| Workflow | Backlog → To Do → In Progress → In Review → Testing → Done. Reviewers and QA can return work to In Progress with a reason. |
| Blockers | Keep the current stage and record a separate blocked flag, reason and timestamp. Require resolution before completion. |
| Overdue | An open item is overdue when its due date precedes today in the workspace time zone. Exclude undated tasks. |
| History | Record actor, timestamp and changed fields for assignments, status, due dates and blockers. |

## Pilot review

Compare weekly reporting minutes per lead with the PM-01 baseline. Track the share of invited contributors who updated work, the share of open tasks with owners and the number of blocked items awaiting action. Agree on targets with pilot leads before rollout.

For every implementation pull request, link the PM identifier, include positive and permission-denial tests where relevant, document setup or migration changes and provide verification steps. Mark a checkbox complete only after merge and verification.

**Available for evaluation** • Team workflows, calendar and Gantt views, opt-in email, timesheets, portfolio reporting, GitHub activity links, project templates and discussions. The first pilot should prioritize the two-team task flow. AI assistance and external customer onboarding remain outside that pilot.
