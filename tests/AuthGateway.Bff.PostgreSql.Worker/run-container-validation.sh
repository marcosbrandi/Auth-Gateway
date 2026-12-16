#!/bin/sh
set -eu

wait_for_worker() {
  name="$1"
  attempt=0
  until curl --fail --silent "http://${name}:8080/health" >/dev/null; do
    attempt=$((attempt + 1))
    if [ "$attempt" -ge 60 ]; then
      echo "Worker ${name} did not become healthy." >&2
      exit 1
    fi
    sleep 2
  done
}

wait_for_worker worker-a
wait_for_worker worker-b

curl --fail --silent --show-error -X POST http://worker-a:8080/test/initialize >/dev/null

curl --fail --silent --show-error \
  -H 'Content-Type: application/json' \
  -d '{"handleHash":"container-shared-session","clientId":"container-test","issuer":"https://issuer.integration.test","subject":"container-subject","sessionId":"container-session","localUserId":"container-user","protectedPayload":"AQIDBA==","createdAt":"2026-12-16T12:00:00Z","lastUsedAt":"2026-12-16T12:00:00Z","idleExpiresAt":"2026-12-16T13:00:00Z","absoluteExpiresAt":"2026-12-17T12:00:00Z","revoked":false,"refreshFencingToken":0}' \
  http://worker-a:8080/sessions >/dev/null

session="$(curl --fail --silent --show-error http://worker-b:8080/sessions/container-shared-session)"
printf '%s' "$session" | grep -q 'container-subject'

protected="$(curl --fail --silent --show-error \
  -H 'Content-Type: application/json' \
  -d '{"value":"cross-container-data-protection"}' \
  http://worker-a:8080/data-protection/protect | tr -d '"')"

unprotected="$(curl --fail --silent --show-error \
  -H 'Content-Type: application/json' \
  -d "{\"value\":\"$protected\"}" \
  http://worker-b:8080/data-protection/unprotect | tr -d '"')"

[ "$unprotected" = "cross-container-data-protection" ] || {
  echo "Shared Data Protection key ring could not unprotect a value from the other worker." >&2
  exit 1
}

echo "Container validation passed: PostgreSQL session sharing and shared Data Protection key ring."
