#!/usr/bin/env bash
# Isolated runner only. Never attach to an existing host stack or external database.
set -euo pipefail
[[ ${GITHUB_ACTIONS:-} == true && ${RUNNER_ENVIRONMENT:-} == github-hosted ]] || exit 2
cd dist/candidate
sha256sum --check --quiet SHA256SUMS
export PILOT_IMAGE=$(cat IMAGE_TAG)
tmp=$(mktemp -d)
project="trial-${GITHUB_RUN_ID}-${GITHUB_RUN_ATTEMPT}"
db="$project-pg"
compose(){ docker compose --env-file /dev/null -p "$project" -f compose.pilot.yaml "$@"; }
sql(){ docker exec -i "$db" psql -X -v ON_ERROR_STOP=1 -U postgres -d pilot "$@"; }
export PILOT_BIND_IP=127.0.0.1 PFX_PATH="$tmp/test.pfx" PILOT_CA="$tmp/test.crt"
export OIDC_ISSUER=https://identity.invalid OIDC_CLIENT_ID=trial OIDC_CLIENT_SECRET=synthetic
export PFX_PASSWORD=$(openssl rand -hex 18)
pw=$(openssl rand -hex 18)
runtime=$(openssl rand -hex 18)
export MIGRATION_DB="Host=$db;Database=pilot;Username=owner_trial;Password=$pw"
export RUNTIME_DB="Host=$db;Database=pilot;Username=run_trial;Password=$runtime"
unset Mail__Host Mail__Port Mail__User Mail__Password Mail__From Mail__AppUrl GitHub__Repository GitHub__TeamId GitHub__Secret
openssl req -x509 -newkey rsa:2048 -nodes -days 1 -subj /CN=localhost -addext 'subjectAltName=IP:127.0.0.1' \
  -keyout "$tmp/test.key" -out "$PILOT_CA" 2>/dev/null
openssl pkcs12 -export -in "$PILOT_CA" -inkey "$tmp/test.key" -out "$PFX_PATH" -passout env:PFX_PASSWORD
chmod 644 "$PFX_PATH"
bash scripts/pilot-preflight.sh
docker run -d --name "$db" -e POSTGRES_DB=pilot -e POSTGRES_PASSWORD="$(openssl rand -hex 18)" postgres:17 >/dev/null
cleanup(){
  docker rm -fv "$db" >/dev/null || true
  compose down --volumes >/dev/null || true
  rm -rf "$tmp"
}
trap cleanup EXIT
for i in {1..40}; do
  docker exec "$db" pg_isready -h 127.0.0.1 -U postgres -d pilot >/dev/null && break
  sleep 1
done
sql <<SQL
CREATE ROLE owner_trial LOGIN PASSWORD '$pw';
CREATE ROLE run_trial LOGIN PASSWORD '$runtime';
ALTER DATABASE pilot OWNER TO owner_trial;
GRANT USAGE ON SCHEMA public TO run_trial;
ALTER DEFAULT PRIVILEGES FOR ROLE owner_trial IN SCHEMA public
  GRANT SELECT,INSERT,UPDATE,DELETE ON TABLES TO run_trial;
SQL
compose create
docker network connect "${project}_default" "$db"
compose up -d
test "$(docker inspect -f '{{.State.ExitCode}}' "$(compose ps -aq migrate)")" = 0
origin=https://127.0.0.1:8443
check(){
  curl --cacert "$PILOT_CA" --retry 15 --retry-delay 2 --retry-all-errors -fsS "$origin/health/ready" >/dev/null
  bash scripts/check-pilot.sh "$origin"
  for route in test/lead demo/signin/admin; do
    test "$(curl --cacert "$PILOT_CA" -sS -o /dev/null -w '%{http_code}' -X POST "$origin/$route")" = 404
  done
}
check
sql -c "INSERT INTO workspaces VALUES (gen_random_uuid(),'Rehearsal')"
test "$(sql -Atc "SELECT has_schema_privilege('run_trial','public','CREATE')")" = f
docker exec "$db" pg_dump -U postgres -Fc pilot > "$tmp/pilot.dump"
sql -c 'CREATE DATABASE restored OWNER owner_trial'
docker exec -i "$db" pg_restore --exit-on-error -U postgres -d restored < "$tmp/pilot.dump"
test "$(docker exec "$db" psql -U postgres -d restored -Atc "SELECT count(*) FROM workspaces WHERE name='Rehearsal'")" = 1
export RUNTIME_DB="${RUNTIME_DB/Database=pilot/Database=restored}"
compose up -d --no-deps --force-recreate app
check
echo 'Verified HTTPS, migration, anonymous access, test-route isolation and restored database startup.'
