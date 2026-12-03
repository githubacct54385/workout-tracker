#!/usr/bin/env bash
# Builds the production image from deploy/Dockerfile, starts it with an empty
# database and checks that the app works from the outside.
# Run from the repository root:  deploy/smoke-test.sh
# Exits non-zero, and prints the container logs, if any check fails.
set -euo pipefail

IMAGE="workout-tracker:smoke-test"
CONTAINER="workout-tracker-smoke-test"
PORT="${SMOKE_TEST_PORT:-18080}"
BASE="http://localhost:${PORT}"

failures=0
pass() { printf '  ok    %s\n' "$1"; }
fail() { printf '  FAIL  %s\n' "$1"; failures=$((failures + 1)); }

cleanup() { docker rm -f "$CONTAINER" >/dev/null 2>&1 || true; }
trap cleanup EXIT

echo "Building image from deploy/Dockerfile..."
docker build --quiet --file deploy/Dockerfile --tag "$IMAGE" . >/dev/null

echo "Starting container on port ${PORT}..."
cleanup
# No volume is mounted: /data comes from the image and starts empty.
docker run --detach --name "$CONTAINER" --publish "${PORT}:8080" \
  --env "ConnectionStrings__Default=Data Source=/data/smoke-test.db" \
  "$IMAGE" >/dev/null

echo "Waiting for the app to start..."
for _ in $(seq 1 60); do
  if curl --silent --output /dev/null "${BASE}/api/health"; then break; fi
  if [ "$(docker inspect --format '{{.State.Running}}' "$CONTAINER")" != "true" ]; then break; fi
  sleep 1
done

# status <path>: prints the HTTP status code for a GET request.
status() { curl --silent --output /dev/null --write-out '%{http_code}' "${BASE}$1" || true; }

echo "Checks:"
health="$(curl --silent "${BASE}/api/health" || true)"
if [[ "$health" == *'"status":"Healthy"'* ]]; then pass "GET /api/health returns Healthy"; else fail "GET /api/health returns Healthy (got: ${health:-no response})"; fi

index="$(curl --silent "${BASE}/" || true)"
if [[ "$index" == *'<div id="app">'* ]]; then pass "GET / serves the front end"; else fail "GET / serves the front end"; fi
if [[ "$index" == *'_framework/blazor.webassembly.js'* && "$index" != *'{fingerprint}'* ]]; then
  pass "index.html references blazor.webassembly.js with no unfilled placeholder"
else
  fail "index.html references blazor.webassembly.js with no unfilled placeholder"
fi

for path in /_framework/blazor.webassembly.js /_framework/dotnet.js /manifest.webmanifest /service-worker.js /some/client/route; do
  code="$(status "$path")"
  if [ "$code" = "200" ]; then pass "GET $path returns 200"; else fail "GET $path returns 200 (got $code)"; fi
done

code="$(status /api/does-not-exist)"
if [ "$code" = "404" ]; then pass "GET /api/does-not-exist returns 404"; else fail "GET /api/does-not-exist returns 404 (got $code)"; fi

if [ "$(docker inspect --format '{{.State.Running}}' "$CONTAINER")" = "true" ]; then
  pass "container is still running"
else
  fail "container is still running"
fi

logs="$(docker logs "$CONTAINER" 2>&1)"
if grep -qE '^(fail|crit):|Unhandled exception' <<<"$logs"; then
  fail "container logs have no errors"
else
  pass "container logs have no errors"
fi

if [ "$failures" -gt 0 ]; then
  echo
  echo "${failures} check(s) failed. Container logs:"
  echo "$logs"
  exit 1
fi

echo "All smoke test checks passed."
