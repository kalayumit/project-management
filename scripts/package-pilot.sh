#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
umask 077
sha=$(git rev-parse --verify 'HEAD^{commit}')
tag="work-pilot:$sha"
out=${1:-"dist/pilot-$sha"}
mkdir -p "$(dirname "$out")"
mkdir "$out"
out=$(cd "$out" && pwd)
stage=$(mktemp -d)
trap 'rm -rf "$stage"' EXIT
git archive "$sha" Dockerfile .dockerignore api web | tar -x -C "$stage"
docker build --label "org.opencontainers.image.revision=$sha" -t "$tag" "$stage"
git archive "$sha" compose.pilot.yaml scripts/pilot-preflight.sh scripts/check-pilot.sh docs | tar -x -C "$out"
docker image save "$tag" | gzip -n > "$out/image.tar.gz"
docker image inspect --format '{{.Id}}' "$tag" > "$out/IMAGE_ID"
printf '%s\n' "$sha" > "$out/COMMIT"
printf '%s\n' "$tag" > "$out/IMAGE_TAG"
(
  cd "$out"
  find . -type f ! -name SHA256SUMS -print0 | LC_ALL=C sort -z | xargs -0 sha256sum > SHA256SUMS
  sha256sum --check --quiet SHA256SUMS
)
echo "Candidate package verified at $out"
