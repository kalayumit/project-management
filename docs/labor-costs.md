# Labor budgets and timesheets

## Set up a budget

Under Insights → Budgets, select a product or project in the relevant team row. Enter the lifetime labor budget in ETB and the team's blended hourly rate for that area. Only team leads and admins can view or edit financial data for their teams. An explicit zero rate is available for nonchargeable time. The budget tracks approved costs and does not prevent overspending.

## Submit and approve

1. Log minutes against assigned tasks. Choose the Monday–Sunday week under Timesheets and inspect the entries before submitting. A submitted week is locked.
2. A different lead or administrator on that team reviews the entries. A return requires a reason and unlocks the week for additional entries. Existing logs are append-only. A team with a single lead needs another authorized reviewer to approve the lead’s own timesheet.
3. Approval requires a configured budget and hourly rate for every represented area. The system groups minutes by area, multiplies hours by the current rate and rounds each charge to the nearest cent, with ties rounded up. Three hours at 200 ETB cost 600 ETB. Approved sheets stay locked. Subsequent rate changes apply to future approvals.

## Read the dashboard

Budget and approved cost are cumulative. Weekly utilization uses logged minutes, including unsubmitted work. The overall ratio includes only people with an allocation for that week. A dash indicates an undefined ratio. The logged-hours total also includes people without allocations. Filter by team to inspect individual workload and the approved weekly cost per member. The dashboard does not include purchases, payroll, taxes or non-labor expenses.

## Project controls

Select **Insights → Project controls** as a lead or admin. Choose the team and active product or project. The first plan records the current labor budget, non-labor allowance and planned finish date. Revising either budget leaves that baseline intact. A positive budget change means an increase. A positive date change means a later finish.

Actual cost includes approved labor charges and approved expenses excluding voids. Remaining budget equals the current combined budget less actual cost. Use one reference per active expense within a team and area. To correct an entry, void it with a reason and record the replacement. A lead or administrator submits an expense. A different lead or administrator in that team must approve it before it counts toward actual cost. Rejection requires a reason. Void a rejected entry before reusing its reference. Expenses recorded before the approval workflow retain their original cost treatment. Approval records a cost and does not initiate a payment.

Set each member’s weekly capacity under Capacity. Enter the minutes reserved for the selected project under Staffing plan. Enter zero to release the reservation. Availability subtracts all that membership’s reservations for the week from its capacity. Overbooking is allowed and flagged. Unset capacity is unknown. Memberships in different teams are separate.

### Health score

Once a baseline exists, start at 100 and apply each applicable deduction once. The score is a rule-based warning for the selected team and area. It does not predict completion probability.

| Condition | Deduction |
| --- | ---: |
| Actual cost exceeds current budget | 30 |
| Otherwise, at least the configured percentage of a positive budget is spent and work remains open | 15 |
| Planned finish slips beyond baseline or passes with open tasks, outside the grace period | 20 |
| Any open task is overdue | 15 |
| Any open task is blocked or waiting on a prerequisite | 15 |
| Any risk is unresolved | 10 |
| A person reserved for this project is over capacity in the selected week | 10 |

Missing capacity triggers a warning without deducting points. Costs cover the full project. Only staffing changes with the selected week.

Use **Health thresholds** after setting the baseline. Budget warnings default to 85% and accept 1–100%. Schedule grace defaults to zero and accepts 0–90 calendar days. A four-day slip with five days of grace does not trigger the schedule deduction. The overdue-task and over-budget checks remain independent.

When a member has positive reservations across two or more areas in the same team and the sum exceeds that membership’s weekly capacity, Staffing plan lists the contributing areas and excess hours. Select an area to adjust its reservation. Unset capacity cannot establish an overbooking. Different team memberships are evaluated separately.

## Weekly executive reports

Under Insights → Weekly reports, team leads and administrators can select a Monday–Sunday period. Reports are generated in the application. Under **Weekly email**, opt in separately for each managed team to receive its latest snapshot and future weekly reports at your verified sign-in address. An administrator must configure the existing SMTP service. Delivery is off by default.

The mail worker checks active membership and lead or admin access before sending. It uses a delivery receipt per member and snapshot. Unsubscribe to stop delivery. If the verified address changes, unsubscribe and subscribe again. An outage spanning multiple weeks resumes with the latest report.

The server checks at startup and every 15 minutes, using the workspace time zone (Africa/Addis_Ababa by default). The first check after Monday starts creates one report per team for the most recently completed week. A unique team and week key prevents duplicate reports across replicas. After longer outages only the latest completed week is generated.

- First completions and logged hours cover the selected week. A reopened task is counted only on its first recorded completion.
- Open and overdue work, unresolved risks, pending expenses and cumulative approved costs reflect the generation time. Later approvals do not rewrite a saved report.
- Staffing conflicts count members overbooked across multiple projects in the week following the report period.

## Cross-team planning

Use **Insights → Availability** to select a week. The list groups active memberships of the same account within one workspace. It covers only teams you lead or administer. A person must have at least two visible memberships to appear. Account names alone do not establish identity.

Set each membership’s share of the person's weekly hours in Capacity. For example, for a 40-hour week split across two teams, enter 24 and 16 hours respectively. The total represents these shares. There is no additional company-wide cap. Any missing share leaves the net total unknown. A team can be over capacity even if the combined total is positive.

Select a booking or choose a project and **Allocate** to adjust the reservation for that week.
