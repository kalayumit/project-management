# Objectives and key results

Under **Insights → Objectives**, select a team. A lead or administrator can draft an objective with an owner and dates, link team products, projects and tasks, and add up to ten numeric measures. Put the unit in the measure name. The target must differ from the baseline. A lower target works for measures such as defects or lead time.

## Review and progress

1. Add one to five different active reviewers in order. Members, leads and administrators can review. The submitter and viewers cannot approve.
2. Submit the objective. The next reviewer sees **Approve** and **Return for changes**. A return requires a reason. A lead may withdraw a pending objective, for example if a reviewer leaves the team.
3. Edit a returned or withdrawn objective and submit it again. Review starts at the first reviewer.
4. Once all reviewers approve, the owner or a lead can record current values using **Check in**. Approved targets and links remain fixed. The team audit history records workflow actions.

The sequence applies to that objective only. It does not change task status transitions. Reviewers use the Objectives screen to find pending requests.

## Portfolio

The team filter applies to the objective summary. Only approved objectives contribute to the average. Pending counts objectives awaiting a decision. Overdue counts approved objectives past their end date with progress below 100%.

For each key result, divide the change from baseline by the target change and cap the result between 0% and 100%. For example, reducing defects from 20 to 10 against a target of 0 earns 50%. Average measures equally within each objective, then average approved objectives equally. Displayed percentages round down. An empty portfolio shows a dash. Manual objectives keep their entered values when a task changes.

## Organization and alignment

A workspace administrator with admin membership in every team can create departments and assign teams under Organization. Parent teams must belong to the same department. Move child teams first. Teams with department objectives or linked parent objectives cannot move between departments.

The owning team controls visibility and approval at each level. Workspace administrators create company objectives. A team administrator in a department can select an approved company objective for a department objective. Team leads can link team objectives to an approved department objective in the same department. Standalone team objectives remain available. Parent links preserve the owning team's access controls. Only parents configured for weighted scoring inherit progress.

## Automatic scoring

Select **Score from linked tasks** and link one or more tasks to replace manual measures. Each task counts equally. The score is the percentage currently Done, so reopening a task reduces progress. Approval fixes the linked set. Manual check-ins are disabled for this mode.

## Quarterly management report

Choose a calendar year and quarter to see approved objectives whose dates overlap that period. Leads and administrators can finalize each review once, with notes. Finalization records the current score at the time of review, even for a past quarter. It does not reconstruct historical task status. Future quarters cannot be finalized. The summary averages only finalized scores. Export the CSV to compare recorded and live progress. Team and department names reflect current assignments.

## Weighted progress

Before submission, a company or department objective can use **Weight approved child objectives**. Assign an integer weight of 1–1000 to each linked child. Weights default to 1. They are relative and do not need to sum to 100. A parent with no approved children scores zero.

For example, one child at 80% with weight 3 and one at 40% with weight 1 yield (80 × 3 + 40 × 1) / 4 = 70%. Each level uses the unrounded scores from the level below. Only approved direct children contribute. People with access to the parent can see the aggregate even if they cannot open every child. Quarterly reviews freeze the computed score at finalization. The portfolio average still gives each visible approved objective one vote.
