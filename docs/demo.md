# Software delivery demo

Use Docker with Compose v2 and a free loopback port 8090. The first build needs access to image and package registries. From the checked-out repository root run

```sh
docker compose -f compose.demo.yaml up --build -d
docker compose -f compose.demo.yaml ps
```

Open [the demo](http://localhost:8090). If the first page is still starting, check `docker compose -f compose.demo.yaml logs demo-app` and refresh. The demo uses its own Compose project, PostgreSQL volume and cookie. Use the demo file alone. Never expose it to a network or store real data in it. Its role picker intentionally has no passwords.

## Walkthrough

1. Sign in as Selam, the administrator. Inspect the dashboard and portfolio. Three teams manage Seneda, CPD Learning and Institutional BI. There are 24 synthetic tasks across three products and three linked projects. The dashboard includes blocked, overdue, in-progress and completed work.
2. In Settings change the organization and workspace names, support contact, accent, landing page or default priority. These values are workspace-specific. Updating them requires administration of every team in that workspace. The default priority applies to newly drafted tasks. Landing page changes apply on reload.
3. Sign out and select Dawit, the team lead. Open Board, select a linked project and inspect the approval blocker, workload and sprint. Open a task to review notes and recorded time.
4. Select Meron, the developer shared by Document Services and Learning Platforms. My Tasks combines her assignments. Data Engineering is outside her scope.
5. Select Yonas, the viewer. Review progress and confirm that editing controls are disabled or absent.

## Stop or start over

`docker compose -f compose.demo.yaml down` stops the demo while retaining changes. Starting it again reuses the sample data. Dates are relative to the first startup.

To permanently discard **only the local demo database**, use `docker compose -f compose.demo.yaml down -v` and run the startup command again. Do not use this reset command with a production deployment.

## Personal workspace walkthrough

From List, select a project and create a task titled “የሙከራ ተግባር”. Try a due date before the start date, correct it and save. Reopen the task, edit the title and press Escape. Decline discard, then save with Ctrl or Cmd + Enter.

Open Profile and choose Dashboard, compact rows, Dark and Amharic. Save and reload. Check the dashboard and switch accounts to confirm the preferences stay personal. See the [usability review](usability.md) for remaining checks.
