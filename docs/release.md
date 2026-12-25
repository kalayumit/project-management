# Internal pilot release checklist

## Planning and reports

Leads use List to create work and Planning to schedule it. Choose a parent from the same team and area for a single level of subtasks. Rank is a nonnegative integer. Lower ranks come first and titles break ties. Sprint and milestone links are optional. The unscheduled backlog includes unfinished items without a sprint, regardless of workflow stage. Closing a sprint preserves the stage and records a revision for every carried item. Finished items remain in the closed sprint. To reopen one, a lead must clear or replace its closed sprint when saving.

Reports use the signed-in member's visible tickets. Team, product, project and planning filters intersect. Products include linked projects. Counts include archived history and count every subtask separately. Blocked, overdue and unassigned overlap within open work. Due today is on time. The default day boundary is Africa/Addis_Ababa, configurable via WorkspaceZone. Workload counts assignments by team membership, not estimated hours.

## Automated checks

Use the disposable environment in pilot.md. The API tests exercise simultaneous use of stale revisions, denied access after membership removal, cross-team assignments, planning and sprint close. Chrome checks the board, inbox, date filter, planning list and report totals against drill-down rows. CI also restores a PostgreSQL dump into a separate database, compares every public table's contents and rolls back a transactional schema change. A second rehearsal builds the previous PR #3 image from a pinned commit, upgrades a disposable database, verifies test login is disabled in production mode and boots the previous image against a restored pre-upgrade copy. The pinned baseline must be updated when the release baseline changes.

## Staging gates still open

- [ ] Operations records the candidate image digest and previous working digest. Provision a private HTTPS environment with real OIDC, restricted database credentials and a separate migration identity. Ensure IntegrationTest and test routes are disabled.
- [ ] Verify authentication, logout, session expiry and revocation with the identity administrator. Confirm only authorized teams can read pilot files. Agree on malware scanning and retention before admitting untrusted uploads.
- [ ] Pilot leads run the README demonstration with representative tasks. Compare team and project totals against the source list. Record defects, severity, owners and evidence.
- [ ] Take a pre-release backup. Restore to an isolated staging database, verify representative files and history, then restart the previous application image against that restored copy. Record recovery time and data loss window.
- [ ] If rollout fails, stop writes, preserve the failed state, reconcile post-backup changes and obtain operations approval before switching traffic to the verified recovery pair. Recheck login, health, totals and write access before reopening.
- [ ] Sign off only after critical defects are closed and recovery is demonstrated. Keep PM-12 open until these results are attached.
