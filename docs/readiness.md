# Internal MVP readiness assessment

**Decision — proceed to isolated staging with synthetic data once the candidate passes CI. Hold the internal rollout.** No evidence of organization sign-in, a live pilot or operational sign-off is recorded here. External commercialization is outside this assessment.

## Evidence by delivery stage

| User journey | Automated evidence | Remaining acceptance evidence |
| --- | --- | --- |
| Authenticate, join two teams and limit access | Disposable cookie identities, direct API denials, role changes and session revocation in scripts/access.py | IT verifies real Keycloak claims, sign-out, callback and session expiry in U01–U03. |
| Assign, prioritize and track across teams | Chrome exercises My Tasks, filters, drag and drop, board persistence, comments and inbox | Leads reconcile their own work, including reassignment and overdue totals in U04–U08. |
| Plan work and control release | Automated dependency, recurrence, sprint carryover, release and permission checks | QA verifies return reasons, readiness decisions and workload assumptions using pilot scenarios. |
| Trace administrative decisions | Team creation, member addition, permission changes, workflow publication and delivery updates write scoped audit rows | Admin checks actor, affected member and chronology. Confirm retention requirements before wider use. |
| Deliver notifications | Local SMTP capture, SignalR sessions and duplicate receipt checks | IT verifies approved SMTP sender, opt-out and test mailbox. GitHub integration is optional and tested with signed fixtures. |
| Recover and deploy | CI scripts exercise PostgreSQL restore, previous-image startup and isolated HTTPS readiness | Operations measures actual recovery time and data loss window on staging and checks representative attachments in U09. |

## Release risks and controls

- **Identity and authorization.** Use the real realm with two teams, shared developer and unrelated user. Verify each negative test before loading company data. Never deploy the test override or its synthetic login endpoints.
- **Operations.** Use one application replica for the pilot. The mail scanner and SignalR connections do not coordinate across replicas. SMTP delivery can repeat if the process stops between sending and recording the receipt.
- **Data handling.** Limit attachments to trusted pilot files. Define an upload scanning policy, retention periods and access review owners. Audit history is an application log with a latest-200 display, not a tamper-resistant archive.
- **Performance.** Workspace refresh loads visible tasks and related records. Measure response times and memory at expected team size. Establish thresholds with operations before expanding the pilot.
- **Usability and localization.** Validate mobile navigation, keyboard workflows and exports with representative names. Check PDF font coverage for Amharic and Tigrinya before relying on those exports.

## Exit criteria

Use [the acceptance checklist](uat.md) and attach the candidate commit, tester, date, observed result and defect references to each case. Run one delivery cycle with the selected teams. Record active contributors divided by invited contributors, owned open tasks divided by open tasks, overdue count and reporting minutes per lead against the agreed baseline. Do not infer adoption from CI results.

The product owner and operations lead should record a go or hold decision after all critical issues are resolved, access isolation and recovery are demonstrated and both leads accept reconciled totals. Until then, PM-01, live sign-in validation, PM-12 staging verification and PM-13 remain open.
