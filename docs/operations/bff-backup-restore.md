# BFF durable session backup and restore

## Scope and recovery invariant

The BFF session database and its ASP.NET Core Data Protection key ring form one recovery unit. Session rows contain protected authentication tickets. Restoring the PostgreSQL database without the matching key ring leaves those tickets undecryptable; restoring only the key ring does not restore sessions.

A recovery point is valid only when the database snapshot and key-ring copy are captured during the same quiesced maintenance window. This repository does not implement an online distributed snapshot coordinator. Operators must quiesce every BFF instance and prevent writes while the pair is captured.

The certificate private key used to encrypt Data Protection keys is a third required recovery dependency. Keep the current and any still-needed historical decryption certificates in the organization's approved secrets/backup system. Never put PFX files, passwords, private keys, connection strings or key-ring contents in source control or ordinary logs.

## Backup procedure

1. Announce a maintenance window and stop routing new requests to every BFF instance.
2. Drain in-flight requests, background work and any other process that can write BFF session, link-transaction or logout-replay rows.
3. Stop all BFF writers. Confirm no process can mutate the BFF tables or Data Protection key ring for the duration of the snapshot.
4. Create a new, access-restricted recovery directory. Record a recovery-point identifier, UTC capture time, database identity, Data Protection application name, and certificate key identifier in a manifest. The manifest must not contain secrets.
5. Create a PostgreSQL custom-format dump:
   ```bash
   pg_dump --format=custom --no-owner --no-acl --file=authgateway-bff.dump "$AUTHGATEWAY_BFF_CONNECTION"
   ```
6. Copy the complete Data Protection key-ring directory, preserving file contents and restrictive permissions, into the same recovery-point directory. Do not copy only the newest key file.
7. Generate and retain cryptographic checksums for the dump, manifest and every key-ring file. Encrypt the recovery set at rest and apply the same access/retention controls used for authentication secrets.
8. Verify the dump can be listed with `pg_restore --list`, verify all recorded checksums, then resume BFF traffic and writers.

If the database and key ring cannot be captured under one quiescence window, do not label the pair as a coordinated recovery point.

## Restore procedure

1. Keep all BFF instances stopped and block traffic. Restore into a clean, isolated PostgreSQL database; do not overwrite a live production database as an ad-hoc recovery step.
2. Verify the recovery-point manifest and checksums before using any artifact.
3. Restore the PostgreSQL dump:
   ```bash
   pg_restore --exit-on-error --no-owner --no-acl --dbname="$AUTHGATEWAY_BFF_CONNECTION" authgateway-bff.dump
   ```
4. Restore the complete key-ring directory to the configured persistent path, preserving restrictive permissions. Make the matching Data Protection application name and the required private decryption certificate(s) available to the BFF.
5. Before starting any BFF instance, run a controlled recovery validation against a known non-production protected-ticket fixture from that recovery point. Verify that the session row is present and the ticket can be unprotected. Do not log the ticket, tokens, cookies or decrypted claims.
6. If the ticket cannot be decrypted, the database/key-ring/certificate set is mismatched or incomplete. Keep the service offline and recover a matching set; never regenerate keys and silently continue with sessions from the old database.
7. Start one BFF instance, verify readiness and safe session retrieval, then restore normal traffic and scale out.

## Important operational limits

- The integration test uses a disposable, uniquely named PostgreSQL database, a custom-format `pg_dump`, a complete key-ring copy and a test-only certificate. It restores both artifacts and proves a persisted ticket is decryptable.
- The test also verifies that restoring the database without its matching key ring fails with a cryptographic error. This is fail-closed behavior, not an automated repair.
- The test quiesces its writers by disposing all providers before capture. Production operators must quiesce all application instances; the library does not coordinate this across processes.
- PostgreSQL point-in-time recovery/WAL archiving and key-ring snapshots must be aligned operationally if they are used instead of this offline dump procedure.
- Back up and test recovery of the certificate private key separately. Losing the certificate may make encrypted key-ring entries unusable even when the database and key-ring files are intact.
- This procedure is an operational baseline, not a claim of production readiness. Retention, monitoring, restore drills, recovery objectives and broader security review remain consumer deployment responsibilities.
