# Internal pilot implementation audit

**Recommendation** • Approve a private staging rehearsal with synthetic data. Hold the live pilot until the [acceptance record](uat.md) is complete.

The original review examined the repository at [PR #22 merge](https://github.com/kalayumit/project-management/commit/6e5faff552133a44e8de5a21a43c7888446be022) and the changes in [PR #23](https://github.com/kalayumit/project-management/pull/23). The [baseline workflow](https://github.com/kalayumit/project-management/actions/runs/51948577272) passed. Use the workflow for the exact candidate commit as release evidence. This review covers code, configuration and automated scenarios. No live tenant, production credentials, real pilot data or load-test measurements were available.

## Candidate assessment through PR 34

The [reviewed baseline](https://github.com/kalayumit/project-management/commit/168f2bc30d1402358e35e023af831a8a65d865d5) includes the [PR 34 integration run](https://github.com/kalayumit/project-management/actions/runs/51981906566). The following findings extend the original assessment. Use the [candidate checklist](pilot-candidate.md) for release evidence. Feature references below use GitHub PR numbers. The original PM backlog IDs remain separate.

| Capability | Implementation and evidence | Remaining gap and owner |
| --- | --- | --- |
| Daily work and navigation | PRs 24–25 added role queues, task filters, board search, subtask progress and onboarding. Chrome checks cover mobile layouts and theme changes. | QA and both leads should rehearse a cross-product handoff, keyboard navigation and Amharic task editing. |
| Planning and capacity | PRs 26 and 30 added planning filters, weekly workload, saved searches and batch reassignment. Each task saves independently. | Lead must reconcile a mixed-success batch and verify the projected load for a shared contributor. Cross-team transfers are outside the batch operation. |
| Reporting and portfolio | PRs 27 and 34 added stage and completion trends, portfolio exports, comparisons, printable summaries and management alerts. | Product owner must reconcile a sample against source tasks. Validate print pagination and Amharic PDF fonts. Escalations reflect current records and have no acknowledgement history. |
| Dependencies and communications | PRs 28–29 added unresolved cross-project links within a team, synced dashboard preferences, dated email reminders and activity search. | IT must verify opt-in delivery against the test mailbox. A receipt cannot guarantee exactly-once delivery after a crash. Cross-team dependency links are outside current scope. |
| Templates, recurrence and release governance | PRs 31–32 added optional checklist enforcement, recurrence reset, milestone progress and separate release approval. | QA should test a reopened recurrence, changed release notes and an independent approver. Administrators must decide which rules to enable per team. |
| Forecasting and costs | PR 33 compares pooled remaining effort to repeated weekly reservations and records baseline variance. | Finance and leads should compare actuals with a completed cycle. Forecast dates assume transferable effort and stable capacity. They do not model holidays or dependency sequencing. |
| Permissions and integrity | This candidate refreshes active membership after acquiring team locks for task saves, delivery writes and rule changes. It checks recent schema columns at readiness. | IT should test concurrent role changes and restore the selected database. Other endpoints still require their existing authorization checks. Readiness samples access and cannot establish all runtime grants. |
| Packaging and operations | The candidate scripts package a commit-specific image and operator documents, validate private IPv4 syntax and verify checksums. | Operations must retain the verified image and recovery pair. A rebuild can resolve different dependencies. Compare the image ID, not just its tag. |

## First delivery cycle

The decisive scenario is a developer receiving a product bug and a project task from different teams. Both must appear once in My Tasks. Leads must see accurate blocked and overdue totals. QA must be able to return work with a reason. Removing one membership must leave the other team's assignments intact. Keep optional financial, mail and integration features out of real use until their owners verify the relevant controls.

| Area | Evidence in the repository | Open decision or test |
| --- | --- | --- |
| Access and identity | Program.cs configures cookie sessions and OIDC. WorkApi.cs resolves active memberships per request. The API suite checks role and team boundaries. | IT must verify issuer, callback, actual identities, local logout, session expiry and suspension. Local logout does not terminate the identity-provider session. |
| Work delivery | WorkApi.cs, Planning.cs and Extensions.cs enforce revisions, team ownership, dependencies and sprint membership. Chrome covers the editor, board and planning flows. | Both leads must reconcile filtered rows with a known task list and record the workflow QA accepts. |
| Knowledge and discussions | TeamTools.cs and Discussions.cs scope pages, files, posts and reminders. Page revisions are preserved. | Decide retention, upload restrictions and handling of personal data. No malware scanner is integrated. Use trusted synthetic attachments during rehearsal. |
| Governance and costs | Objectives.cs, Organization.cs, Performance.cs and ProjectControls.cs implement approvals, quarterly snapshots, timesheets and costs. | Validate independent reviewers, ETB rates, zero-rate cases and corrections. Existing time entries are append-only. |
| Resource planning | Availability groups visible memberships by workspace and identity. Reservations are weekly. | Each team must record its share of a person's capacity. Two full allocations can overstate availability. No company-wide cap is enforced. |
| Reports and notifications | WeeklyBrief.cs generates weekly snapshots. EmailWorker.cs uses SMTP and receipts. CI tests a local mail sink. | Confirm recipients and mail policy before enabling SMTP. A successful send followed by a failed receipt write may duplicate mail. Longer outages skip earlier weeks. |
| Recovery | The CI workflow checks a disposable database restore, rollback and a private HTTPS configuration. | The rollback workflow uses a historical pinned build. Rehearse the actual incumbent image with its matching backup before replacing any populated deployment. |

## Architecture and engineering priorities

The Angular client, same-origin ASP.NET Core API, background workers and PostgreSQL database form one deployable application. Retain this architecture for the pilot. Its single transaction boundary is useful for task changes and history, project generation, approvals and charges. A separate service would add deployment work before there is evidence of a scaling need.

| Priority | Finding and impact | Disposition and verification |
| --- | --- | --- |
| Before staging | Readiness previously checked one table. A partially migrated database could pass. | Candidate checks pending migrations and a required page column. CI removes a read grant in a disposable database, expects 503 and restores the grant. This is a sample of runtime permissions. |
| Before staging | Private responses and open editor state need consistent handling across account and role changes. | Candidate enforces secure production cookies, API cache restrictions and response headers. It resets active views on changed membership permissions. Test with a shared contributor in two browser sessions. |
| Before staging | Every workspace refresh transferred all historical page bodies. | Candidate fetches one current revision per page and batches older versions ten at a time. A 13-revision fixture checks a single current record and two history batches. No latency claim is implied. |
| Before live use | The application relies on environment-specific secrets, certificates, identity and database permissions. | Operations records the exact image and HTTPS check, then runs U01–U09 and U13–U15. No secrets belong in the evidence log. |
| Next engineering cycle | A visible tab polls the full workspace every 30 seconds. Current pages, tasks, posts, expenses and logs still grow with usage. The weekly worker reads task history. | Measure response bytes and p50/p95 durations at representative volume. Prioritize paging discussions and logs, incremental refresh and query-plan review. |
| Next engineering cycle | The root Angular component and template contain many feature domains. The build uses npm install. | Extract one feature at a time behind typed services, starting with knowledge and reporting. Commit a reviewed dependency lock and use reproducible installs. Preserve Chrome coverage. |
| Before expanding beyond the pilot | Localized strings, assistive technology, export rendering, backup retention and operational monitoring need real environment evidence. | Assign Amharic review, keyboard and screen-reader checks, restore ownership and alert delivery. Record failures and retest dates. |

## Performance evidence to collect

Use the same reviewed image and synthetic dataset throughout. Record team, task, discussion and page counts, browser version, network conditions and active sessions. In the browser network panel measure the workspace response size and request duration for initial sign-in, repeated refresh, and task save. Capture at least 30 samples per scenario, with one user and again with the planned number of concurrent users. Record median and p95 separately. Add more revisions to one page, verify that the workspace response still has one version, and open history to verify scoped batches. Agree on pass thresholds before measuring. Save aggregate measurements only.

## Backlog status

PM-03 and PM-05 through PM-11 have implementation evidence. Leave PM-01 open for team selection and baseline measurement, PM-02 for host and identity confirmation, PM-04 for live sign-in and access evidence, PM-12 for staging acceptance and PM-13 for the completed delivery cycle. A green integration run alone does not close those items.
