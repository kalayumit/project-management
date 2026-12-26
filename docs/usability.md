# Internal workspace usability review

Reviewed the seeded demo in Chrome. Visual samples covered the desktop dashboard, the task editor at 1280 × 720 and the dark Amharic dashboard at desktop and 390 px widths. Browser automation also exercises mobile navigation. These are engineering checks. Pilot feedback is still needed.

| Priority | Finding | Change and verification |
| --- | --- | --- |
| High | Closing an editor could lose an in-progress change. | Confirm before discarding. Edit a title, press Escape, decline discard and verify the new title remains. |
| High | A reversed date range interrupts creation. | Show validation inside the editor. Correct the dates and create the same draft. |
| Medium | A long form pushes actions below the fold. | Group planning fields and keep Save visible. The desktop sample shows the title focus ring and footer together. Verify keyboard save by reopening the task. |
| Medium | Team defaults cannot describe each member’s preferred workspace. | Save a personal landing page, density, language and theme. Reload and sign in as another member to check isolation. |
| Medium | English labels remained beside Amharic dashboard counters. | Localize the team count and connection state. Preserve entered project names and task text. |
| Medium | Only the first few destinations fit on a phone. | The navigation strip scrolls horizontally. Check discoverability with pilot users, especially for Profile and reporting. |

## Follow-up before wider rollout

- Have Amharic-speaking team members review wording and line wrapping. Complete administration, advanced views and server error translations. Check Ethiopic export rendering separately.
- Test the drawer with a screen reader, keyboard-only navigation and 200% zoom. Measure contrast for each accent and verify system theme changes on real devices.
- Ask a team lead and a contributor to create, assign and reschedule a task across two projects. Record wrong-project selections, abandoned drafts and places where help was needed.
