#!/usr/bin/env bash
# Builds the production image from deploy/Dockerfile, starts it with an empty
# database and checks that the app works from the outside.
# Run from the repository root:  deploy/smoke-test.sh
# Exits non-zero, and prints the container logs, if any check fails.
# Checks the API, the front end, and sign-up, sign-in state and sign-out.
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
build_log="$(mktemp)"
if ! docker build --progress=plain --file deploy/Dockerfile --tag "$IMAGE" . >"$build_log" 2>&1; then
  echo "Image build failed. Build output:"
  cat "$build_log"
  rm -f "$build_log"
  exit 1
fi
rm -f "$build_log"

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

headers="$(curl --silent --dump-header - --output /dev/null "${BASE}/" | tr '[:upper:]' '[:lower:]' || true)"
for name in strict-transport-security content-security-policy x-content-type-options x-frame-options referrer-policy; do
  if grep -q "^${name}:" <<<"$headers"; then pass "GET / sends ${name}"; else fail "GET / sends ${name}"; fi
done

code="$(status /api/does-not-exist)"
if [ "$code" = "404" ]; then pass "GET /api/does-not-exist returns 404"; else fail "GET /api/does-not-exist returns 404 (got $code)"; fi

# Sign-up writes to the database, so this also proves the migrations ran
# inside the image. The account is throwaway and lives only in this container.
cookies="$(mktemp)"
email="smoke-test-$(date +%s)-$RANDOM@example.test"
password="smoke test passphrase $RANDOM"
api() { curl --silent --cookie "$cookies" --cookie-jar "$cookies" "$@" || true; }

code="$(api --output /dev/null --write-out '%{http_code}' --header 'Content-Type: application/json' \
  --data "{\"email\":\"${email}\",\"password\":\"${password}\"}" "${BASE}/api/auth/register")"
if [ "$code" = "200" ]; then pass "POST /api/auth/register creates an account"; else fail "POST /api/auth/register creates an account (got $code)"; fi

me="$(api "${BASE}/api/auth/me")"
if [[ "$me" == *"\"email\":\"${email}\""* ]]; then pass "GET /api/auth/me returns the signed-in user"; else fail "GET /api/auth/me returns the signed-in user (got: ${me:-no response})"; fi

settings="$(api "${BASE}/api/settings")"
if [[ "$settings" == *'"weightUnit":"Lb"'* ]]; then pass "GET /api/settings returns the user's settings"; else fail "GET /api/settings returns the user's settings (got: ${settings:-no response})"; fi

code="$(api --output /dev/null --write-out '%{http_code}' --request POST "${BASE}/api/auth/logout")"
after="$(api --output /dev/null --write-out '%{http_code}' "${BASE}/api/auth/me")"
if [ "$code" = "204" ] && [ "$after" = "401" ]; then pass "POST /api/auth/logout signs the user out"; else fail "POST /api/auth/logout signs the user out (logout $code, then me $after)"; fi
rm -f "$cookies"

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
