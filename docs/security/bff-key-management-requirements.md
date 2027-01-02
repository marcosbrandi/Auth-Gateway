# Cryptographic key-management requirements — BFF

**Status:** Requirements draft (absorbed into master 2027-01-02 from PR #40; criteria P5-14b/P7-04). No production key-management provider, custody model or deployment mechanism is selected or approved by this document.

## 1. Key classes and purpose

| Key material | Purpose | Required handling |
|---|---|---|
| ASP.NET Core Data Protection key ring | Protects persisted BFF tickets and other protected payloads | Persistent across instances/restarts; protected at rest; backed up with matching database recovery point |
| Certificate private key(s) used to encrypt Data Protection keys | Allows authorized BFF instances to decrypt protected key-ring entries | Private-key access restricted to BFF runtime and approved recovery custodians; backup and restore tested |
| OIDC issuer signing key(s) | Signs issuer tokens; separate from BFF ticket protection | Issuer-side lifecycle, rollover and JWKS publication; never reuse as Data Protection encryption key |
| OAuth provider/client secrets | Authenticates the BFF to upstream providers | Secret store/runtime injection; never stored in source, image, logs or browser |
| Database credentials | Authenticates BFF to PostgreSQL | Dedicated least-privilege identity; rotate independently; never reuse operator/backup credentials |

This document covers BFF Data Protection and its certificate dependency in detail. Issuer signing keys and upstream client secrets require their own issuer/provider-specific lifecycle review.

## 2. Mandatory lifecycle controls

### Generation and provenance
- Generate keys/certificates using approved cryptographic providers and documented algorithms/key sizes.
- Record non-secret identifiers, purpose, algorithm, creation time, activation time, expiry and owner.
- Do not generate an unrelated ephemeral production key ring on container startup.
- Separate environments and applications; do not share production key material with development, CI or staging.

### Storage and access
- Store private keys in a managed KMS/HSM or an equivalently protected certificate/secret store where feasible. A file-based fallback requires documented OS/container permissions, encryption-at-rest, host controls and restricted operator access.
- Separate runtime read/decrypt permissions from key-administration and backup/restore permissions.
- Use dedicated identities and least privilege; prohibit broad shared administrator credentials for routine application access.
- Audit key creation, retrieval, export, rotation, deletion, policy changes and recovery operations.
- Never commit private keys, PFX files, passwords, Data Protection key-ring contents or live secrets to Git, container images, ordinary artifacts or logs.

### Rotation and overlap
- Define a documented rotation schedule and event-driven rotation triggers.
- Introduce a new key/certificate before retiring the old one; verify all active instances can read the new material.
- Retain old decryption capability for at least the maximum lifetime of data protected by it, plus the agreed recovery/backup retention window.
- Do not delete a historical decryption certificate while any retained backup or protected ticket may still require it.
- Test rollover with multiple BFF instances and a persisted ticket created before rotation; verify retrieval after rotation and restart.
- Treat suspected compromise differently from routine rotation: revoke/disable compromised material, assess exposed tickets, invalidate affected sessions as needed and execute the incident plan.

### Backup and recovery
- Treat PostgreSQL session state, the complete Data Protection key ring, and every required certificate private key as one logical recovery set.
- Capture database and key ring under the documented all-writers-quiesced procedure, or use a separately designed and validated coordinated snapshot mechanism.
- Encrypt backups at rest and in transit; store copies off-host/off-account where practical; restrict restore access and log all retrieval.
- Keep a non-secret manifest containing recovery-point ID, UTC capture time, database identity, Data Protection application name, key/certificate identifiers, checksums and format/version metadata.
- Verify checksums and restore into an isolated clean environment. Demonstrate that a known protected ticket can be unprotected without logging its contents.
- Define and measure RPO/RTO. A successful unit/integration test is not a production restore drill.

### Destruction and compromise
- Document cryptographic erasure/deletion approval, propagation to replicas/backups and retention exceptions.
- For compromise, identify affected key IDs and protected-data window, revoke compromised credentials/certificates, rotate dependent secrets, invalidate sessions where required, preserve forensic evidence and record the incident.
- Never silently create replacement keys when existing protected data cannot be decrypted; fail closed and follow recovery/incident procedures.

## 3. Operational acceptance evidence

Before production approval, retain evidence for:
- [ ] Inventory of key classes, owners, purpose, algorithms and identifiers.
- [ ] Approved storage/custody design and threat assessment.
- [ ] Runtime, administrator and recovery access matrix with audit evidence.
- [ ] Initial provisioning and secure deployment procedure.
- [ ] Multi-instance rotation/overlap test including pre-rotation ticket retrieval.
- [ ] Certificate expiry monitoring and actionable alerts.
- [ ] Clean-host restore of database, key ring and private certificate material.
- [ ] Backup encryption, off-host retention, access review and periodic restore drill.
- [ ] Documented compromise, revocation, session invalidation and recovery exercise.
- [ ] RPO/RTO targets and measured results.

## 4. Current repository evidence and gaps

The BFF documentation requires persistent Data Protection keys and the certificate private key used to encrypt them. The coordinated backup/restore runbook correctly treats the database and key ring as one recovery unit and identifies the certificate private key as an additional dependency. The container test harness validates PostgreSQL plus key-ring restoration with test-only certificate material.

Not yet demonstrated by that harness:
- production KMS/HSM or equivalent custody;
- separation and audit of runtime, administrator and recovery access;
- rotation/retention policy for historical decrypting certificates;
- independent recovery of private certificate keys on a clean host;
- encrypted off-host backup storage, retention and restore authorization;
- production RPO/RTO and periodic restore drills.

## 5. Decision record

No provider, HSM/KMS, certificate store, rotation cadence, retention period, RPO or RTO is selected here. These decisions require the final hosting/security design and explicit owner approval. This requirements draft must be challenged by an independent security reviewer before being marked approved.
