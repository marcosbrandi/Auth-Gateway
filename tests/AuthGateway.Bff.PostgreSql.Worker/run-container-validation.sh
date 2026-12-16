#!/bin/sh
set -eu

wait_for_service() {
  name="$1"
  attempt=0
  until curl --fail --silent "http://${name}:8080/health" >/dev/null; do
    attempt=$((attempt + 1))
    if [ "$attempt" -ge 60 ]; then
      echo "Service ${name} did not become healthy." >&2
      exit 1
    fi
    sleep 2
  done
}

wait_for_service fake-issuer
wait_for_service worker-a
wait_for_service worker-b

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

# Obtain one durable BFF cookie from worker A and replay that same opaque
# cookie against both independent workers. The shared key ring and PostgreSQL
# store must make the ticket readable on worker B.
curl --fail --silent --show-error -c /tmp/bff-cookies \
  -X POST http://worker-a:8080/test/seed-session >/dev/null

# curl's cookie jar scopes this host-only cookie to worker-a. Extract its
# opaque value and send it explicitly when targeting worker-b, as a load
# balancer would do when routing the same browser session to another replica.
session_cookie="$(awk '$6 == "authgateway.bff.session" { print $7 }' /tmp/bff-cookies)"
[ -n "$session_cookie" ] || {
  echo "Worker A did not issue the expected BFF session cookie." >&2
  exit 1
}

# Hold the fake issuer's one-time refresh response open so the second worker
# is forced to contend while the first worker owns the durable refresh lease.
curl --silent --show-error -b /tmp/bff-cookies \
  -o /tmp/worker-a-refresh.body -w '%{http_code}' \
  http://worker-a:8080/access-token > /tmp/worker-a-refresh.status &
refresh_pid=$!

attempt=0
while :; do
  issuer_state="$(curl --fail --silent --show-error http://fake-issuer:8080/test/issuer/state)"
  printf '%s' "$issuer_state" | grep -q '"entered":true' && break
  attempt=$((attempt + 1))
  if [ "$attempt" -ge 60 ]; then
    echo "The first worker did not reach the fake issuer token endpoint." >&2
    kill "$refresh_pid" 2>/dev/null || true
    exit 1
  fi
  sleep 1
done

# A concurrent request on worker B must not redeem the same refresh token.
worker_b_status="$(curl --silent --show-error -H "Cookie: authgateway.bff.session=$session_cookie" \
  -o /tmp/worker-b-contended.body -w '%{http_code}' \
  http://worker-b:8080/access-token)"
[ "$worker_b_status" = "401" ] || {
  echo "Expected worker B to defer while worker A owns the refresh lease; got HTTP $worker_b_status." >&2
  exit 1
}

issuer_state="$(curl --fail --silent --show-error http://fake-issuer:8080/test/issuer/state)"
printf '%s' "$issuer_state" | grep -q '"count":1' || {
  echo "The fake issuer observed more than one refresh redemption during contention." >&2
  exit 1
}

curl --fail --silent --show-error -X POST http://fake-issuer:8080/test/issuer/release >/dev/null
wait "$refresh_pid"

[ "$(cat /tmp/worker-a-refresh.status)" = "200" ] || {
  echo "Worker A did not complete its refresh successfully." >&2
  cat /tmp/worker-a-refresh.body >&2
  exit 1
}
[ "$(tr -d '"' < /tmp/worker-a-refresh.body)" = "container-refreshed-access-token" ] || {
  echo "Worker A did not receive the expected refreshed access token." >&2
  exit 1
}

# Worker B must now load the committed ticket from PostgreSQL rather than
# attempting another issuer redemption or returning its stale cookie ticket.
worker_b_refreshed="$(curl --fail --silent --show-error -H "Cookie: authgateway.bff.session=$session_cookie" \
  http://worker-b:8080/access-token | tr -d '"')"
[ "$worker_b_refreshed" = "container-refreshed-access-token" ] || {
  echo "Worker B did not observe the committed refreshed ticket." >&2
  exit 1
}

issuer_state="$(curl --fail --silent --show-error http://fake-issuer:8080/test/issuer/state)"
printf '%s' "$issuer_state" | grep -q '"count":1' || {
  echo "The fake issuer redemption count changed after worker B loaded the refreshed ticket." >&2
  exit 1
}

echo "Container validation passed: shared PostgreSQL sessions, shared Data Protection, single refresh redemption and cross-worker refreshed ticket visibility."
