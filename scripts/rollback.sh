#!/usr/bin/env bash
set -euo pipefail
[[ "${CI:-}" == true && "${COMPOSE_FILE:-}" == compose.yaml:compose.test.yaml ]]
db() { docker compose exec -T db "$@"; }
network=$(docker inspect -f '{{range $name, $_ := .NetworkSettings.Networks}}{{$name}}{{end}}' "$(docker compose ps -q db)")
candidate=$(docker compose images -q app | head -1)
export PGPASSWORD=$(db printenv POSTGRES_PASSWORD)
backup=$(mktemp)
cleanup() {
  docker rm -f pilot-rehearsal >/dev/null 2>&1 || true
  rm -f "$backup"
}
trap cleanup EXIT
start() {
  docker run -d --name pilot-rehearsal --network "$network" -p 127.0.0.1:18080:8080 \
    -e PGPASSWORD -e ASPNETCORE_ENVIRONMENT="$3" \
    -e "ConnectionStrings__Work=Host=db;Username=postgres;Database=$2" "$1"
  curl -fsS --retry 15 --retry-delay 1 --retry-all-errors http://127.0.0.1:18080/health/ready ||
    { docker logs pilot-rehearsal; exit 1; }
}
stop() { docker rm -f pilot-rehearsal; }
db createdb -U postgres before_upgrade
start pilot-previous before_upgrade IntegrationTest
stop
db psql -U postgres -d before_upgrade -v ON_ERROR_STOP=1 -c "UPDATE workspaces SET name='Rollback witness'"
db pg_dump -U postgres -Fc before_upgrade > "$backup"
start "$candidate" before_upgrade Production
[[ $(curl -s -o /dev/null -w '%{http_code}' http://127.0.0.1:18080/api/work) == 401 ]]
[[ $(curl -s -o /dev/null -w '%{http_code}' -X POST -H 'X-Work: 1' http://127.0.0.1:18080/test/lead) == 404 ]]
db psql -U postgres -d before_upgrade -v ON_ERROR_STOP=1 -c 'SELECT count(*) FROM "Plans"'
stop
db createdb -U postgres previous_copy
db pg_restore -U postgres --exit-on-error --single-transaction -d previous_copy < "$backup"
start pilot-previous previous_copy IntegrationTest
curl -fsS -c "$backup.cookies" -H 'X-Work: 1' -X POST http://127.0.0.1:18080/test/lead
curl -fsS -b "$backup.cookies" http://127.0.0.1:18080/api/work | grep -q Alpha
rm -f "$backup.cookies"
[[ $(db psql -U postgres -d previous_copy -Atc 'SELECT name FROM workspaces') == 'Rollback witness' ]]
stop
db dropdb -U postgres previous_copy
db dropdb -U postgres before_upgrade
