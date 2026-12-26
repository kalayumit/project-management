# Internal pilot candidate

**Decision pending.** Use synthetic data during the private rehearsal. The package contains no live configuration. Keep secrets, evidence, identity mappings and backups outside the public repository and CI artifacts.

## Build and verify

- [ ] Release owner records the candidate commit and confirms the integration and recovery workflow passed for that exact revision. From a trusted checkout run `bash scripts/package-pilot.sh` with Git, GNU utilities and Docker on Linux. The script builds committed files and creates a new directory under dist. The optional package workflow produces the same layout.
- [ ] Compare COMMIT and IMAGE_ID with the values recorded by the release owner through a trusted channel. Verify the artifact digest when downloading from CI. Checksums detect corruption, not provenance.
- [ ] Extract into a fresh directory and run these commands there. Use the same architecture as the build host.

```bash
set -euo pipefail
sha256sum --check SHA256SUMS
docker image load -i image.tar.gz
export PILOT_IMAGE="$(cat IMAGE_TAG)"
test "$PILOT_IMAGE" = "work-pilot:$(cat COMMIT)"
test "$(docker image inspect --format '{{.Id}}' "$PILOT_IMAGE")" = "$(cat IMAGE_ID)"
```

## Rehearsal gates

- [ ] Operations records the prior image, takes a database backup and proves recovery on an isolated copy. Verify representative attachments, approvals and task history. Keep writes closed on failure.
- [ ] IT supplies the private address, hostname, trusted certificate, verified OIDC callback and distinct migration and application logins using [the deployment guide](uat.md). Use the loaded image instead of rebuilding in step 1. Leave optional mail and GitHub variables unset until approved.
- [ ] Run `bash scripts/pilot-preflight.sh`. Verify the actual database roles and grants separately. Start the private stack using step 4 of the deployment guide. Confirm migration exit status, readiness and the expected running image.
- [ ] Run `bash scripts/check-pilot.sh "$PILOT_ORIGIN"`. Confirm the demo and fixture sign-in routes are absent. Verify sign-in and session expiry for both teams. Ensure a suspended user loses access, a viewer cannot change work, and changes to a released record fail.
- [ ] QA records the [acceptance cases](uat.md), [onboarding exercise](onboarding.md), measured performance and two-team outcomes in a private copy of the [evidence log](pilot-evidence.md).
- [ ] Product owner and operations record go or hold with commit, image ID, recovery point, date, owners and unresolved defects. Hold for any access failure, data inconsistency, missing recovery evidence or unsuccessful core handoff. Follow [recovery instructions](release.md) if rollback is required.
