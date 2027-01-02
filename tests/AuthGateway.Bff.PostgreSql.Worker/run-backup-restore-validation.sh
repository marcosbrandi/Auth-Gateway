#!/bin/sh
set -eu

old_payload="${1:?expected the pre-rollover protected payload}"
new_payload="${2:?expected the post-rollover protected payload}"

export PGPASSWORD=postgres
source_db="authgateway_bff_container_test"
restore_db="authgateway_bff_restore_test"

echo "Creating coordinated PostgreSQL and Data Protection key-ring backup."
pg_dump --host=postgres --username=postgres --dbname="$source_db" --format=custom --file=/backup/bff-database.dump
tar -czf /backup/data-protection-key-ring.tar.gz -C /source-keyring .

test -s /backup/bff-database.dump
test -s /backup/data-protection-key-ring.tar.gz

echo "Restoring the database into an independent PostgreSQL instance."
pg_restore --host=postgres-restore --username=postgres --dbname="$restore_db" --exit-on-error /backup/bff-database.dump

echo "Restoring the matching Data Protection key ring."
tar -xzf /backup/data-protection-key-ring.tar.gz -C /restore-keyring
# The worker image runs as the non-root .NET container user (APP_UID=1654).
# Restore tooling runs as root so the restored volume is writable by that worker.
chown -R 1654:1654 /restore-keyring
chmod -R u+rwX /restore-keyring
# Start the restored worker only after the database and key ring are both restored.
touch /restore-keyring/.restore-ready

attempt=0
until curl --fail --silent http://worker-e-restored:8080/health >/dev/null; do
  attempt=$((attempt + 1))
  if [ "$attempt" -ge 60 ]; then
    echo "Restored worker did not become healthy." >&2
    exit 1
  fi
  sleep 2
done

restored_session="$(curl --fail --silent --show-error http://worker-e-restored:8080/sessions/container-shared-session)"
printf '%s' "$restored_session" | grep -q 'container-subject' || {
  echo "Restored PostgreSQL database did not contain the expected BFF session." >&2
  exit 1
}

old_unprotected="$(curl --fail --silent --show-error \
  -H 'Content-Type: application/json' \
  -d "{\"value\":\"$old_payload\"}" \
  http://worker-e-restored:8080/data-protection/unprotect | tr -d '"')"
[ "$old_unprotected" = "cross-container-data-protection" ] || {
  echo "Restored key ring could not decrypt the pre-rollover payload." >&2
  exit 1
}

new_unprotected="$(curl --fail --silent --show-error \
  -H 'Content-Type: application/json' \
  -d "{\"value\":\"$new_payload\"}" \
  http://worker-e-restored:8080/data-protection/unprotect | tr -d '"')"
[ "$new_unprotected" = "cross-container-data-protection-after-rollover" ] || {
  echo "Restored key ring could not decrypt the post-rollover payload." >&2
  exit 1
}

echo "Coordinated backup/restore passed: PostgreSQL session state and the matching Data Protection key ring were restored into independent containers."
