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

Actual cost includes approved labor charges and recorded expenses excluding voids. Remaining budget equals the current combined budget less actual cost. Use one reference per active expense within a team and area. To correct an entry, void it with a reason and record the replacement. No separate expense approval or payment is implied.

Set each member’s weekly capacity under Capacity. Enter the minutes reserved for the selected project under Staffing plan. Enter zero to release the reservation. Availability subtracts all that membership’s reservations for the week from its capacity. Overbooking is allowed and flagged. Unset capacity is unknown. Memberships in different teams are separate.

### Health score

Once a baseline exists, start at 100 and apply each applicable deduction once. The score is a rule-based warning for the selected team and area. It does not predict completion probability.

| Condition | Deduction |
| --- | ---: |
| Actual cost exceeds current budget | 30 |
| Otherwise, at least 85% of a positive budget is spent and work remains open | 15 |
| Planned finish slips beyond baseline or passes with open tasks | 20 |
| Any open task is overdue | 15 |
| Any open task is blocked or waiting on a prerequisite | 15 |
| Any risk is unresolved | 10 |
| A person reserved for this project is over capacity in the selected week | 10 |

Missing capacity triggers a warning without deducting points. Costs cover the full project. Only staffing changes with the selected week.
