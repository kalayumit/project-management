# Internal pilot • First team session

**Goal** — Take a sample task from intake through assignment, a blocker, review and completion. Confirm that each participant sees the right team and can explain their next action.

## Before the session

For a local rehearsal, follow the [demo instructions](demo.md) and use only the sample accounts. For staging, the pilot owner and IT must complete the [entry checklist](uat.md) first. Use separate browser profiles for each identity. Never share credentials.

The facilitator records the build, team names, support contact and session date in the [evidence log](pilot-evidence.md). Choose two teams and a shared contributor. Use synthetic examples such as the Checkout product, Receipts project and a task named “Show the receipt number after payment”. Agree that a successful test shows the same number on screen and on the receipt.

## Run a 20-minute handoff

| Minutes | Participant | Action and expected result |
| --- | --- | --- |
| 0–3 | Everyone | Open Profile, select the language and appearance you prefer and save. Use Jump to page to open Dashboard. Check the team context before editing. |
| 3–6 | Administrator | In List, create the example task without an assignee. Set a due date and high priority. On Dashboard, open it from Assign an owner and assign the contributor. The task leaves that queue. |
| 6–10 | Contributor | Open My Tasks and select Open. Find the receipt task, start it using the team workflow and add a blocker explaining which sample receipt is missing. Confirm it appears under Blocked. |
| 10–14 | Team lead | Open Resolve blockers. Supply the missing example in a comment and agree who clears the blocker. Check the Board after the contributor clears it and submits the work for review. |
| 14–17 | Reviewer and contributor | Verify both numbers. Follow the configured approval steps to reach Done. Check that the task leaves Open and appears under Done. |
| 17–20 | Viewer and QA | Inspect Upcoming deadlines using a second open task due tomorrow. Confirm that the viewer cannot change it. Switch to the unrelated account and verify it cannot find the task by title or direct link. |

## Understand the dashboard

Each role queue shows the first three matching open tasks ordered by due date. The heading counts every match. A shared contributor can see separate queues for different roles. Your next tasks covers assignments in teams where you are a Member. My Tasks covers your assignments across roles.

Workspace totals include all visible teams. For a missing assignment, clear My Tasks filters, verify the product and project, then ask the lead to check the assignee and active membership. A blocked task can also be overdue. The quick filter counts overlap.

## Close the session

Record pass, fail or blocked for each handoff with the expected result, observed result, task reference, role and redacted evidence. For a defect, add the reproduction steps, browser, language, owner and retest date. Stop the exercise if another team's restricted data appears. Notify the pilot owner privately and keep sensitive details out of screenshots.

The lead reviews unresolved blockers daily. At cycle end the product owner reviews the [acceptance criteria](uat.md) with QA and operations and records a rollout or hold decision. This rehearsal alone does not authorize rollout.
