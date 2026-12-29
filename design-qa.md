# Design QA — Login page

**Findings**

- [P1] Rendered comparison is blocked.
  Location: signed-out entry screen.
  Evidence: the selected design is visible in the conversation at 1440 × 1024. The Angular production build completed, the Docker demo stack is running, and `GET /` returns 200. A browser-rendered screenshot could not be captured because the browser access host is unavailable.
  Impact: layout, typography, artwork crop, SSO interaction, and responsive behavior cannot be confirmed against the selected design.
  Fix: capture the signed-out page at 1440 × 1024 in a browser, then compare it with the selected design.

**Open Questions**

- None. The login screen is intended to expose organization SSO only.

**Implementation Checklist**

- Capture the rendered login page and compare it with the selected design.
- Confirm the organization SSO button reaches the configured Keycloak redirect.
- Check a narrow viewport and keyboard focus state.
- Configure OIDC for the demo mode if local sign-in is required; `GET /login` returns 503 until an identity provider is configured.

**Follow-up Polish**

- Review brand naming across the remaining pages as the page-by-page rebrand continues.

## Comparison record

- Source visual truth: selected generated login design 1 in the conversation; 1440 × 1024 pixels.
- Implementation screenshot: unavailable; browser rendering could not be captured. HTTP check: `GET /` returned 200 and `GET /login` returned 503 with the OIDC configuration message.
- Viewport: source target 1440 × 1024; implementation viewport unavailable.
- CSS size and density normalization: unavailable for the implementation; source displayed at its native 1440 × 1024 size.
- State: signed out, organization SSO entry.
- Full-view comparison evidence: unavailable because the app could not be served.
- Focused region comparison evidence: unavailable for the same reason.
- Comparison history: no visual comparison completed; no visual fixes were based on screenshot evidence.
- Blocker: the browser access host is unavailable, so no implementation screenshot or visual comparison could be captured.

final result: blocked
