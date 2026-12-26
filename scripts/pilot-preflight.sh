#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
for key in PILOT_IMAGE MIGRATION_DB RUNTIME_DB PFX_PATH PFX_PASSWORD OIDC_ISSUER OIDC_CLIENT_ID OIDC_CLIENT_SECRET; do
  if [[ -z ${!key:-} ]]; then echo "Missing $key" >&2; exit 1; fi
done
fail(){ echo "$1" >&2; exit 1; }
[[ $PFX_PATH == /* && -f $PFX_PATH && -r $PFX_PATH && -s $PFX_PATH ]] || fail 'Expected a readable absolute certificate file'
[[ $OIDC_ISSUER =~ ^https://[^/[:space:]]+(/[^[:space:]]*)?$ ]] || fail 'Expected an HTTPS issuer'
[[ $RUNTIME_DB != "$MIGRATION_DB" ]] || fail 'Use separate runtime and migration connections'
bind=${PILOT_BIND_IP:-127.0.0.1}
[[ $bind =~ ^(0|[1-9][0-9]{0,2})(\.(0|[1-9][0-9]{0,2})){3}$ ]] || fail 'Invalid IPv4 address'
IFS=. read -r first second third fourth <<< "$bind"
for octet in "$first" "$second" "$third" "$fourth"; do
  (( octet <= 255 )) || fail 'Invalid IPv4 octet'
done
case "$bind" in
  127.0.0.1|10.*|192.168.*|172.1[6-9].*|172.2[0-9].*|172.3[01].*) ;;
  *) fail 'Expected loopback or a private IPv4 address' ;;
esac
docker compose --env-file /dev/null -f compose.pilot.yaml config --quiet
echo 'Pilot configuration checks passed. Verify database roles, TLS and identity on the private host.'
