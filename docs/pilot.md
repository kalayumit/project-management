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
