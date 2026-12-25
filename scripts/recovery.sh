#!/usr/bin/env bash
set -euo pipefail
# Only the disposable CI database is eligible.
[[ "${CI:-}" == true && "${COMPOSE_FILE:-}" == compose.yaml:compose.test.yaml ]]
db() { docker compose exec -T db "$@"; }
sql() { db psql -XAt -U postgres -v ON_ERROR_STOP=1 -d "$1" -c "$2"; }
backup=$(mktemp)
trap 'rm -f "$backup"' EXIT
db pg_dump -U postgres -Fc work > "$backup"
db createdb -U postgres recovery_test
db pg_restore -U postgres -d recovery_test --exit-on-error --single-transaction < "$backup"
# Compare sorted contents independent of physical row order.
snapshot() {
  for table in $(sql "$1" "SELECT tablename FROM pg_tables WHERE schemaname='public' ORDER BY tablename"); do
    echo "$table"
    sql "$1" "SELECT row_to_json(r)::text FROM \"$table\" r ORDER BY 1"
  done | sha256sum
}
expected=$(snapshot work)
[[ "$(snapshot recovery_test)" == "$expected" ]]
# Rehearse a failed schema change in the isolated copy.
sql recovery_test 'BEGIN; ALTER TABLE "Tickets" DROP COLUMN "Title"; ROLLBACK;'
[[ "$(snapshot recovery_test)" == "$expected" ]]
db dropdb -U postgres recovery_test
echo "Restored data matches source. Transaction rollback preserved all rows."
