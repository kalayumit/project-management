# Internal pilot deployment and acceptance

**Release status** • Awaiting staging verification. Record the build digest, environment, date, tester, expected and actual results and evidence for every case. Use synthetic data until access checks pass.

## Entry checklist

- [ ] Product owner names two teams, their leads, one shared contributor, QA, a viewer and an unrelated test account. Agree on success thresholds and the length of the delivery cycle.
- [ ] Operations records the approved commit, container digest, target hostname, deployment owner, previous image and recovery point. Keep SMTP and external integrations disabled until their test recipients and configuration are approved.
- [ ] IT confirms the callback and identity mapping. Use the exact realm issuer and subject, never a display name.
- [ ] QA prepares the [evidence log](pilot-evidence.md) and a redacted task list. Record one product bug and one separate project task with different owners or deadlines.

## Deploy to a private test host

1. Use the reviewed commit. Build with `docker build -t work-pilot:$(git rev-parse --short HEAD) .`. Set PILOT_IMAGE to this tag on the same host, or the immutable registry digest. Record the previous digest. Back up PostgreSQL and validate recovery before changing a populated database.
2. Prepare a dedicated PostgreSQL 17 database. Supply MIGRATION_DB for a schema owner and RUNTIME_DB for a separate application login. The runtime login needs schema usage and table read/write access. Configure default privileges for tables created by the migration owner and grants on existing tables. Keep schema modification privileges with the migration account. Test both connections from the container network.
3. Supply the absolute PFX_PATH readable by the non-root container, PFX_PASSWORD, OIDC_ISSUER, OIDC_CLIENT_ID and OIDC_CLIENT_SECRET through the deployment environment. Keep secrets out of Git and logs. Use a certificate matching the internal hostname. Restrict PILOT_BIND_IP to the private interface or use the loopback default. Register the exact HTTPS callback including port 8443 and /signin-oidc. Set WORKSPACE_ZONE if the pilot uses a different time zone.
4. Export the deployment variables in the host shell. Run `bash scripts/pilot-preflight.sh` then `docker compose --env-file /dev/null -f compose.pilot.yaml up -d`. Confirm the migration service exits successfully and the app remains healthy. This configuration uses an external database and direct HTTPS. Never combine it with compose.test.yaml.
5. Check /health/live and /health/ready over HTTPS. Verify unauthenticated /api/work returns 401 and POST /test/lead returns 404. Bootstrap the first administrator using [the pilot setup](pilot.md). Verify the realm subject before granting any access.
6. On a failed migration or failed smoke check, keep traffic closed. Follow [the recovery checklist](release.md). Record the recovered version and reconcile any writes before resuming.

## Read-only staging verification

Run the following from an authorized host with access to the private application. Set PILOT_ORIGIN to the HTTPS origin including the port. Set PILOT_CA to the internal CA bundle path when the host trust store does not include the issuer.

```bash
bash scripts/check-pilot.sh "$PILOT_ORIGIN"
```

The script checks liveness, readiness, the web root, anonymous API status and response headers. It does not send credentials, follow redirects or modify data. A 503 requires checking migration status, database connectivity and runtime grants before admitting users. The runtime account needs read access to the EF migrations history table as well as the application schema. Keep migrations under the separate migration identity. A passing check does not exercise OIDC.

## Acceptance cases

Use two teams with a shared developer, one lead per team, a viewer, an administrator and an unrelated account. Use a product with a linked project and a standalone project.

| ID | Tester and action | Expected result |
| --- | --- | --- |
| U01 | IT signs in through Keycloak, signs out and lets a second session expire | The registered callback succeeds. Protected requests require sign-in again after logout or expiry. |
| U02 | Admin creates teams, adds members and changes a viewer to a member | The directory and access reflect the saved role. A duplicate membership is rejected. |
| U03 | Admin suspends a shared developer in one team and then restores them | The next request excludes that team's data. The other team remains available. Prior history survives restoration. |
| U04 | Leads assign a product bug and an independent project task to the same developer | Both appear in My Tasks. Filters and reassignment remove only the expected rows. |
| U05 | Developer blocks a bug, clears it and sends it through review and testing | Completion while blocked fails. Sending work back requires a reason. Activity shows each change. |
| U06 | Viewer attempts an edit. An unrelated user attempts to open a known attachment | Neither action succeeds. A permitted user sees the discussion and downloads the correct file. |
| U07 | Lead ranks work, links a subtask and closes a sprint | Finished items stay in the old sprint. Unfinished ones move once and retain history. |
| U08 | Lead reconciles open, blocked, overdue, unassigned and done totals | Every count matches its rows. Product totals include each linked project item once. |
| U09 | Operations restores a copy and starts the preceding image | Login, sample history and files are intact. Record elapsed recovery time and data loss window. |

## Governance and notifications

| ID | Tester and action | Expected result |
| --- | --- | --- |
| U10 | Lead disables a shortcut and requires a reason on another transition. Test the form, board and direct request. | The server rejects the disabled path, missing reasons and disconnected designs. A concurrent publish prompts a reload. |
| U11 | Admin restricts comments, time and completion. Delegate delivery on one team only. | Direct requests follow grants. An unrelated team cannot read the audit trail. The administrator can identify each change. |
| U12 | Use an approved test mailbox with verified identity. Enable all options, assign a due task and mention the tester. Disable mail and repeat. | Assignment, mention and one deadline reminder arrive. New events after opt-out do not send email. In-app alerts still work. |

## Additional pilot checks

| ID | Tester and action | Expected result |
| --- | --- | --- |
| U13 | QA saves 13 revisions of a knowledge page with a trusted attachment. Open the history and download the original. | Refresh returns only revision 13. History loads 12–3 and then 2–1. Original file contents match. A user outside the team cannot read history or files. |
| U14 | IT changes access while a contributor has team work open. Trigger a refresh and recheck after the polling interval. | No stale editor or privileged view remains after the access change is received. Other team access is retained. A denied write creates no new revision. |
| U15 | QA tests a narrow screen, keyboard navigation, English and Amharic. Operations records the workload sample from the [audit](pilot-audit.md). | Essential controls are reachable, Ethiopic text renders, measurements meet pre-agreed thresholds and no task is lost. |
| U16 | Lead creates a sequential project from a template, posts a discussion and schedules a reminder. | Correct prerequisites, searchable thread, correct notification audience and date. A muted participant receives no new thread alert. |
| U17 | Two reviewers submit, return, revise and approve an objective. Finalize the quarter and change live progress. | Review order and comment are retained in the workflow evidence. The finalized score stays fixed. |
| U18 | Finance tests one returned timesheet and an expense with distinct submitter and approver. Allocate one contributor across two projects. | Self-approval is denied. Costs count once after approval, rate changes preserve prior charges and an overbooking identifies both projects. |
| U19 | Operations enables an approved test mailbox only, subscribes to a weekly report, checks its totals and unsubscribes. | Only authorized recipients receive the correct weekly snapshot. New reports stop after opt-out. Keep delivery disabled if unverified. |

Cases U16–U19 apply when those features enter the pilot. Record the reason and owner for each exclusion. If users can reach an unverified optional feature, restrict the pilot to synthetic data for that feature.

## Decision record

- [ ] Both leads confirm the demonstration and name the teams for one delivery cycle.
- [ ] Capture baseline reporting time and agreed thresholds for active use, ownership and reporting effort.
- [ ] Attach test results, defects, severity, owners and retest dates. Resolve critical defects. Stop rollout for unauthorized disclosure, incorrect permissions, lost work, unreconciled counts or an unverified recovery path.
- [ ] Operations and the product owner record the release decision, date and rollback owner.

## Sprint and capacity release checks

Run these cases on the candidate build and attach redacted evidence to the [pilot log](pilot-evidence.md). Record any failed case, owner and retest outcome before sign-off.

| Case | Setup and action | Expected result |
| --- | --- | --- |
| Rank integrity | As lead, record the backlog order. Filter to high or urgent and attempt to drag. Clear filters and choose Rank. | Filtered rows cannot move. Original order survives reload. A deliberate move in the full backlog persists. |
| Sprint scope | Add one open urgent task without owner or estimate and one completed urgent task. Select that sprint. | Only the open task contributes to the three relevant filters. It counts once in All items. |
| Weekly allocation | Set 480 minutes, assign a task due this week estimated at 600 minutes and log 120 minutes against it. Use a member without other work. | Load is 120 logged plus 480 remaining, 125% allocated and 2 hours over. Open the task from Due this week. |
| Zero and unset | Compare a member with zero capacity and an hour of work against a member with no limit. | The first is over by an hour. Only the second appears under Capacity unset. No invalid percentage appears. |
| Access and language | Repeat as a viewer in Amharic and check a shared contributor in each team. | Viewer cannot change limits or rank. No unrelated assignments appear. Totals stay scoped to the team when filtering rows. |
