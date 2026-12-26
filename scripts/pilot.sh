#!/usr/bin/env bash
set -euo pipefail
[[ "${CI:-}" == true && "${COMPOSE_FILE:-}" == compose.yaml:compose.test.yaml ]]
tmp=$(mktemp -d)
export PILOT_IMAGE=local-pilot:ci PFX_PATH="$tmp/pilot.pfx" PFX_PASSWORD=test-only
export OIDC_ISSUER=https://identity.invalid OIDC_CLIENT_ID=ci OIDC_CLIENT_SECRET=ci
db() { docker compose exec -T db "$@"; }
docker tag "$(docker compose images -q app | head -1)" "$PILOT_IMAGE"
db createdb -U postgres pilot_ci
db psql -U postgres -v ON_ERROR_STOP=1 -d pilot_ci <<'SQL'
CREATE ROLE pilot_runtime LOGIN PASSWORD 'disposable';
ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO pilot_runtime;
SQL
export MIGRATION_DB="Host=db;Database=pilot_ci;Username=postgres;Password=$(db printenv POSTGRES_PASSWORD)"
export RUNTIME_DB="Host=db;Database=pilot_ci;Username=pilot_runtime;Password=disposable"
network=$(docker inspect -f '{{range $name, $_ := .NetworkSettings.Networks}}{{$name}}{{end}}' "$(docker compose ps -q db)")
printf 'networks:\n  default:\n    external: true\n    name: %s\n' "$network" > "$tmp/network.yaml"
pilot() { docker compose -p pilot-ci -f compose.pilot.yaml -f "$tmp/network.yaml" "$@"; }
cleanup() {
  if [[ "$?" != 0 ]]; then pilot logs; fi
  pilot down
  rm -rf "$tmp"
}
trap cleanup EXIT
openssl req -x509 -newkey rsa:2048 -nodes -days 1 -subj /CN=localhost -addext subjectAltName=DNS:localhost -keyout "$tmp/key" -out "$tmp/crt"
openssl pkcs12 -export -out "$PFX_PATH" -inkey "$tmp/key" -in "$tmp/crt" -passout env:PFX_PASSWORD
chmod 644 "$PFX_PATH"
pilot up -d
curl --cacert "$tmp/crt" --retry 15 --retry-all-errors --retry-delay 1 -fsS https://localhost:8443/health/ready
[[ $(curl --cacert "$tmp/crt" -s -o /dev/null -w '%{http_code}' https://localhost:8443/api/work) == 401 ]]
[[ $(curl --cacert "$tmp/crt" -s -o /dev/null -w '%{http_code}' -X POST https://localhost:8443/test/lead) == 404 ]]

PILOT_CA="$tmp/crt" bash scripts/check-pilot.sh https://localhost:8443
# Disposable database only. Exercise the runtime role with a required read grant missing.
db psql -U postgres -v ON_ERROR_STOP=1 -d pilot_ci -c 'REVOKE SELECT ON "KnowledgePages" FROM pilot_runtime'
[[ $(curl --cacert "$tmp/crt" -s -o /dev/null -w '%{http_code}' https://localhost:8443/health/ready) == 503 ]]
db psql -U postgres -v ON_ERROR_STOP=1 -d pilot_ci -c 'GRANT SELECT ON "KnowledgePages" TO pilot_runtime'
PILOT_CA="$tmp/crt" bash scripts/check-pilot.sh https://localhost:8443
