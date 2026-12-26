#!/usr/bin/env bash
set -euo pipefail
[[ "${CI:-}" == true ]]
demo(){ docker compose -p work-demo-ci -f compose.demo.yaml "$@"; }
cleanup(){
  if [[ "$?" != 0 ]]; then demo logs; fi
  demo down -v
}
trap cleanup EXIT
demo up --build -d
ready(){ curl -fsS --retry 20 --retry-all-errors --retry-delay 1 http://127.0.0.1:8090/health/ready; }
ready
demo restart demo-app
ready
node scripts/demo.cjs
