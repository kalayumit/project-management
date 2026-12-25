# Team workspace

## Disposable test

Use an isolated Compose project with port 8080 free. Never use IntegrationTest with real data. This environment accepts synthetic identities without a password. Normal startup disables the test endpoint.

```sh
cp -n .env.example .env
export COMPOSE_FILE=compose.yaml:compose.test.yaml
export COMPOSE_PROJECT_NAME=worktest
bash scripts/smoke.sh
python3 scripts/access.py
docker compose down -v
unset COMPOSE_FILE COMPOSE_PROJECT_NAME
```

Before teardown, open http://127.0.0.1:8080 and run the following in that page's developer console for a local lead session.

```js
await fetch('/test/lead',{method:'POST',headers:{'X-Work':'1'}})
location.reload()
```

Select List, choose Alpha, create a product and add a bug assigned to developer. Edit the bug and reopen it to review both revisions. Repeat as developer or reader to compare access. The outside account belongs to Other.

## Internal sign-in

Supply Oidc__Authority (exact HTTPS Keycloak realm issuer), Oidc__ClientId and Oidc__ClientSecret to the app process through deployment secrets. Register the confidential client callback at the HTTPS app origin under /signin-oidc. Configure HTTPS before pilot use. The app uses the OIDC code flow and a local session cookie. Sign out clears the app cookie only. Without configuration the API stays closed. Confirm login, callback, session expiry and logout with IT.

For a new installation run the following once in psql after migrations. Set the psql variables issuer and subject to the realm issuer and first administrator's Keycloak sub.

```sql
BEGIN;
INSERT INTO workspaces VALUES (gen_random_uuid(),'Internal') RETURNING id AS workspace \gset
INSERT INTO "Teams" VALUES (gen_random_uuid(), :'workspace','Engineering') RETURNING "Id" AS team \gset
INSERT INTO "Members" ("Id","TeamId","Issuer","Subject","Name","Role") VALUES (gen_random_uuid(), :'team', :'issuer', :'subject','Pilot administrator','Admin');
COMMIT;
```

Use authenticated JSON POST requests with X-Work set to 1. GET /api/work returns team and workspace IDs. POST /api/teams accepts workspace and name. POST /api/members accepts teamId, subject, name and role (Lead, Member or Viewer). Admins add members within their teams. The Administration tab lists only teams you administer. Create a team within the selected workspace, then add members using their exact Keycloak subject IDs. Search by name, choose a role and select Save role. Suspend or restore access without deleting history. Suspension leaves existing assignments visible to the team. Reassign them before continuing work. Administrator accounts are protected from changes through this screen. Leads create areas with one or more team IDs via /api/areas. The UI creates one-team areas. Archiving is permanent in this release. Tickets use UUID keys and revision checks. Team workflow rules apply to all ticket updates.

## My Tasks, workflow and discussion

The landing view combines assignments across teams. Product filters include linked projects. Due by is inclusive and excludes undated items. Refresh manually or wait 30 seconds with the editor closed. Choose List or Board to create work. Select a card and change its status to move it. Team leads can enable reopening and direct review approval. Return to In Progress requires a reason. Clear the blocker before closing. The server rejects stale revisions.

Each comment supports one team mention and one private attachment up to 2 MiB. Files are stored in PostgreSQL and downloaded as binary data. No malware scanning is configured. Use trusted pilot files only. The inbox shows unread assignments and mentions. Reading an alert does not change the task.

CI runs scripts/browser.cjs in Chrome after the API tests on disposable data. Run the browser test once per fresh stack. Its test scenario creates an assignment, checks a date filter, moves the card, checks the inbox, posts a comment and removes the assignment.

## Dashboard, board and live inbox

My Tasks remains the landing view. Dashboard summarizes every accessible task, including archived history. Choose a metric to open Reports with the matching scope. The attention list shows the first eight blocked items or items due today or earlier, sorted by due date.

Open a task to review details, discussion and history in the side drawer. Escape closes the drawer and discards unsaved edits. Drag cards between workflow columns or use the Status selector for keyboard and touch input. Moves requiring a reason, owner or blocker resolution open the drawer. Invalid transitions do not save.

SignalR uses the signed-in session at /live/inbox. An assignment or mention sends a refresh signal to the recipient after commit. The client fetches the authorized workspace again. Live indicates a connected hub. Periodic sync checks every 30 seconds while visible and retries the connection. The current pilot assumes one application instance.

## Search and scheduling

Type in the header to search accessible tasks by title, task UUID, description, blocker, type, team, area or assignee. Every word must match. Filters intersect and follow you between Search, Calendar and Gantt. Selecting a product includes linked projects. Date bounds include both endpoints and apply to deadlines.

Calendar places tasks on their due dates. Gantt displays an inclusive span from start to deadline, clipped to the selected month. A missing start becomes a one-day marker. Tasks without deadlines remain searchable. Open a result, date entry or bar to edit the task.

## Time and capacity

Estimates and manual entries use whole minutes. Save estimates in the task editor. Logging time is separate from saving the task. Leads can record their own time on team tasks. Members can record their own time on assigned tasks. Entries are append-only. The daily limit is 1,440 minutes per team membership. The pilot does not consolidate limits across teams.

Select a date in Capacity to see its Monday–Sunday week. Leads and admins set available minutes for each active contributor on their team. Unset means no comparison is available. Zero represents no availability. Weekly load adds the member’s time recorded that week to outstanding estimates on open tasks assigned to that membership and due that week. Remaining effort is the estimate less all time recorded on that task, floored at zero. Done tasks contribute only recorded hours. Work is not spread across multiple weeks. Review missing estimates and undated work before using totals for planning. Team allocations for a shared contributor must be coordinated by the leads.

## Dependencies, automation and views

In List or Board, leads configure team rules and add optional text, number or date fields under Automation and custom fields. The rules apply on subsequent saves. A blocked task can be raised to Urgent and a bug to at least High. Clearing a blocker does not automatically lower priority.

Leads can choose up to 50 same-team prerequisites in the drawer. Work can start before a prerequisite finishes. Closing requires all prerequisites to be done. A completed prerequisite cannot reopen while a completed task depends on it. The drawer shows direct links in both directions.

Repeat every accepts 1–365 days and requires a due date. Completion creates one new backlog task with dates shifted from the previous schedule. The new task retains owner, estimate, custom values and repeat interval. It starts without sprint, milestone, parent, dependencies, comments or logged time. Clear the interval on the next open task to stop recurrence.

Save a named view in Search, Calendar or Gantt. Saving the same name replaces that account’s filters. Reports downloads the selected metric and matching rows after refreshing access. Excel and PDF include title, team and area, owner, status, priority, deadline and estimated and actual minutes. The PDF uses the bundled Roboto font. Use Excel for scripts outside its character coverage.

## Releases and executive portfolio

Portfolio covers every visible area, including archived areas. Direct task totals keep linked projects separate from their parent product. When viewing all teams, select a specific team before drilling into a shared area or change the team in Delivery. Leads can record versions, issues and risks, set owners, target dates and response notes, and edit their status. Assign a version from the task drawer. Use Ready before Released. Finish or move outstanding linked tasks before releasing. Released records are read-only.

Sprints reconstructs end-of-day remaining and total task counts from recorded revisions in the workspace time zone. For sprints over 365 elapsed days it samples intervals. Scope changes include transfers to another sprint. Velocity counts completed tickets, including subtasks, captured at closure. For older closed sprints without a snapshot it uses the finished items still linked to them.

## GitHub integration

The pilot supports one repository and one team. Leave the three optional variables unset to disable event ingestion. Deploy the public HTTPS route /hooks/github behind a gateway that forwards the original body and GitHub headers. Keep the rest of the pilot private. Set GitHub__Repository to the exact owner/repository name, GitHub__TeamId to the authorized team UUID, and GitHub__Secret to a unique random value from the deployment secret store. Restart the pilot app.

A repository administrator must configure the same webhook secret, JSON payloads, SSL verification and push and pull_request events. Put PM: followed directly by the task UUID in a commit message or PR title or body. A signed event links the commit or PR in the task drawer. Only reference tasks whose team is permitted to see the linked repository metadata. The app stores the first line, link, state and event time. It never changes workflow status from a webhook. Payloads are limited to 5 MiB and 500 distinct links. No historical import is performed.

For acceptance, push a test commit with a task reference, open and merge a referenced PR, then verify its state in the drawer after reopening. Redeliver an event and confirm a single link. Verify unrelated teams cannot open the task. CI uses synthetic signed deliveries only.

## Governance and notification setup

Use Workflow to publish a team transition matrix. Admins and leads can edit the six existing stages’ connections. Off forbids a move, Allow permits it and Reason requires a transition note. Every stage must be reachable from Backlog and have a path to Done. Existing ownership, blocker and dependency rules still apply. Until first publication the original workflow policy applies.

Under Administration, expand Permissions for a member or lead. Comments, time logging and completion can be restricted. Members may receive delivery register access. Leads retain delivery access. Viewers remain read-only. Only team admins can load that team's latest 200 audit events. Task revision history remains available in each task drawer.

Email is opt-in per team. The identity provider must include email and email_verified in the ID token. The server ignores submitted destination addresses. Supply Mail__Host, Mail__Port, Mail__From and Mail__AppUrl with the internal HTTPS URL. Use Mail__User and Mail__Password if required. Use STARTTLS in the pilot. Leave the host unset to disable the worker. The disposable test stack uses Mailpit on loopback port 18025.

Notification scans run every minute in the pilot. A reminder is sent once per membership, task and deadline when the open task falls within the selected 0–14 day window. Updating preferences starts a new eligibility window for assignment and mention alerts. Sign in again and save preferences after a verified address changes. Use a single replica. See [readiness assessment](readiness.md).
