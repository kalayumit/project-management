#!/usr/bin/env bash
# Read-only HTTP checks for an operator-supplied private staging origin.
set -euo pipefail
origin=${1:?Pass the approved HTTPS pilot origin}
origin=${origin%/}
[[ "$origin" =~ ^https://[a-zA-Z0-9.-]+(:[0-9]+)?$ ]] || { echo "Expected an HTTPS origin without a path" >&2; exit 2; }
options=(--silent --show-error --proto '=https' --connect-timeout 5 --max-time 15)
if [[ -n "${PILOT_CA:-}" ]]; then options+=(--cacert "$PILOT_CA"); fi
headers=$(mktemp)
trap 'rm -f "$headers"' EXIT
check_status() {
  local actual
  actual=$(curl "${options[@]}" -D "$headers" -o /dev/null -w '%{http_code}' "$origin$1")
  if [[ "$actual" != "$2" ]]; then
    printf '%s returned %s (expected %s)\n' "$1" "$actual" "$2" >&2
    exit 1
  fi
  printf '%s %s\n' "$1" "$actual"
}
check_status /health/live 200
check_status /health/ready 200
check_status / 200
grep -Eiq '^x-frame-options: *DENY' "$headers"
check_status /api/work 401
grep -Eiq '^cache-control:.*no-store' "$headers"
grep -Eiq '^x-content-type-options: *nosniff' "$headers"
echo "HTTPS and anonymous access checks passed. Interactive sign-in and UAT require separate evidence."
