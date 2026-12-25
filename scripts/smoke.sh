#!/usr/bin/env bash
set -euo pipefail
base=http://127.0.0.1:8080
check() {
  curl -fsS --retry 15 --retry-delay 2 --retry-all-errors "$base/health/ready" | grep -q '"status":"ready"'
  curl -fsS "$base/health/live" >/dev/null
  curl -fsS "$base/" | grep -q '<work-root>'
}
docker compose up --build -d
check
docker compose restart app
check
