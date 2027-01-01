# ADR-009: Token-entry, OP-session and refresh-family association

**Identifier note:** Renumbered from ADR-006 to ADR-009 by owner decision DEC-150 (2027-01-01), resolving CONFLICT-04. This record was formerly cited as "ADR-006 token-entry"; the dynamic provider registry keeps ADR-006. Decision content, acceptance date and implementation status are unchanged.

**Status:** Accepted by owner on 2026-12-20; implementation integrated and validated in `master` on 2026-12-27.
**Decision scope:** Production persistence and issuance/revocation behavior for OpenIddict token entries. The original ADR approval did not itself authorize integration; PR #63 was separately authorized and merged on 2026-12-27. This ADR does not authorize deployment or production migration execution.

## Context

The read-only review recorded in [Issue #61](https://github.com/marcosbrandi/Auth-Gateway/issues/61) found that refresh families were selected without a resource discriminator, replay revoked every token for an account/client, and app-only logout selected token entries by searching an OpenIddict payload for the raw `sid`. The test-only PostgreSQL probe in PR #59 demonstrated that an outer request transaction can cover OpenIddict token-entry writes and an association write for the exercised authorization-code/token paths.

## Accepted decisions

1. **Grant cardinality remains one logical ClientGrant per Account + OidcClient.** Refresh families are separate by OP session and resource context.
2. **Refresh family key:** `(ClientGrantId, OpSessionId, CanonicalResourceContext)`. The canonical resource context is derived only from the validated token principal's resource/audience set. Values are normalized deterministically and must not be taken from an untrusted raw request parameter. In the current implementation, `SetResources(client.ClientId)` establishes exactly one resource: the registered client ID. No-resource refresh issuance fails closed. If multi-resource issuance is introduced later, its sorted canonical resource set becomes the family discriminator.
3. **Active-family uniqueness:** PostgreSQL enforces at most one active family for the complete key. Historical revoked/expired families may coexist.
4. **Token association:** each OpenIddict token entry generated for an authenticated OP session is associated with exactly one internal `OpSession` and `ClientGrant`, keyed by the opaque OpenIddict token-entry ID. A refresh-token entry additionally references exactly one `RefreshTokenFamily`; other token types do not receive a fabricated family association. Raw tokens and raw `sid` are never persisted in this association.
5. **Fail closed:** missing/mismatched session, client, grant, resource context or required refresh family, and association persistence failures abort token issuance. An existing token-entry ID may not be silently reassigned to another session/grant/family.
6. **Access-token claim profile:** `sid` is removed from the Access Token destination and retained in the ID Token destination. The request pipeline carries validated internal `OpSessionId` and `ClientGrantId` in request-scoped `HttpContext.Items`: authorize sets them before authorization-code generation, and token exchange resolves them from the incoming token-entry association before issuing successors. The post-`CreateTokenEntry` handler uses those internal IDs and does not depend on `sid` being present in a filtered access-token principal. The ID Token session/logout contract remains unchanged.
7. **JWT residual validity:** self-contained JWT access tokens retain the accepted five-minute lifetime and may remain usable until expiry after central revocation. No introspection or online validation is introduced by this ADR.
8. **Refresh rotation:** lookup, consumption and successor association use the exact family key. Rotation remains atomic and has no grace window.
9. **Replay:** replay revokes only the exact family identified by the consumed token's keyed hash and the OpenIddict token entries associated with that family. It must not revoke all tokens for the Account + ClientGrant. Access JWTs not represented as family refresh entries remain subject to the accepted five-minute residual window.
10. **App-only logout:** preserve FLOW-09. It ends only the selected consumer application's session for the current OP session: revoke the matching ClientGrant's families and all associated token entries for that ClientGrant + OP session. It does **not** terminate the central OP session and does not affect another OP session for the same account/client.
11. **Sign-out everywhere:** remains the separate explicit operation. It terminates all OP sessions for the account and revokes all associated token entries and refresh families across those sessions.
12. **Production transaction:** one PostgreSQL transaction encloses OpenIddict token-entry creation, domain association persistence, refresh-family state changes and authorization-code/refresh consumption. Normal OAuth/OIDC protocol errors that intentionally persist security state (notably replay revocation) commit that state. Unexpected exceptions and association failures roll back. HTTP 4xx alone is not a rollback criterion.

## Persistence design

Introduce a domain association entity with:
- unique `OpenIddictTokenEntryId` (opaque ID from OpenIddict after `CreateTokenEntry`);
- required `OpSessionId`;
- required `ClientGrantId`;
- nullable `RefreshTokenFamilyId`, required only for refresh-token entries;
- token type and expiry metadata needed for precise querying and bounded cleanup.

The association is a lookup/index owned by Auth-Gateway; OpenIddict remains owner of protocol token artifacts. It stores no raw token, raw payload or raw `sid`. The FK to the OpenIddict table is intentionally not duplicated as a domain relationship; the opaque entry ID is protected by a unique constraint and verified against OpenIddict before revocation.

Existing family rows with null resource are backfilled from their owning grant's registered client ID before the column becomes required. The migration must fail rather than silently invent a value when the grant/client relationship cannot be resolved.

## Rollout compatibility

OpenIddict token payloads are not reliably persisted for the current JWT access/ID and opaque refresh-token profile. Therefore pre-existing refresh-token entries cannot be safely backfilled to an internal OP session and exact family using payload inspection. After this association implementation is deployed, those legacy refresh tokens fail closed at refresh and their clients must reauthenticate. Existing domain refresh-family rows are migrated by backfilling the current registered client ID as their resource context. The five-minute self-contained access-token residual window remains unchanged.

## Cleanup and diagnostics

Association retention must be coordinated with OpenIddict token-entry pruning. Cleanup is idempotent and must not remove an association while its token entry can still be selected for revocation or audit. Missing associations during security operations fail closed and emit safe diagnostics. Audit records use internal IDs and reason codes only; no raw tokens or raw `sid`.

## Acceptance tests

- Same Account + Client, two OP sessions: replay in A cannot revoke B.
- Same session, two resource contexts: replay/rotation in A cannot affect B.
- App-only logout revokes only selected ClientGrant + OP session; central OP session and other sessions remain active.
- Sign-out everywhere revokes all sessions/families/token associations for the account.
- Refresh rotation selects the exact resource family and rejects missing/ambiguous context.
- Duplicate active-family creation and concurrent rotation are deterministic under PostgreSQL constraints.
- Token association is unique, idempotent where safe, and fails closed on mismatches.
- Injected association failure rolls back token entries and authorization-code redemption.
- Replay protocol error commits the targeted security revocation.
- Pruning/cleanup is idempotent and does not create a revocation gap.
- Access JWT omits `sid`; ID Token retains it; access-token lifetime remains five minutes.

## Implementation sequence

A. Resource normalization, null-resource backfill, non-null constraint and active-family uniqueness.
B. Token-entry association entity, EF mapping and migration.
C. OpenIddict generation observer ordered after `CreateTokenEntry`, plus production request transaction boundary.
D. Exact-family rotation/replay and association-based app/global logout revocation.
E. Cleanup, audit/diagnostics, PostgreSQL concurrency and lifecycle acceptance tests.
F. Update the roadmap only after exact-head CI validates the implementation PR; integration and production migration remain separate gates.

## Explicit exclusions

No introspection/reference-token conversion, no access-token lifetime change, no new client/audience API, no global logout UX change, no merge, no deployment and no execution of a production migration are included.

> The dated implementation sections below are historical snapshots. Their pre-merge statements are superseded by the final integration record at the end of this ADR.

## Implementation status — 2026-12-23 (historical snapshot)

The implementation is in Draft PR [#63](https://github.com/marcosbrandi/Auth-Gateway/pull/63), branch `feature/session-token-entry-associations`.

- Exact-head workflow [#51464353068](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/51464353068) passed on `3a1f209d253d61994d6c9d1090c83869ed0112fe`: Issuer 59/59, BFF 32/32, BFF PostgreSQL 24/24, Markdown validation, Release build and Issuer Docker image build.
- Refresh liveness is checked for every refresh grant, including `offline_access`; missing association/context and ended-session failures are audited with fixed reason codes and safe internal identifiers.
- `TokenEntryAssociationCleanupService` calls OpenIddict pruning with a caller-supplied token-creation threshold, then removes up to 500 associations whose token entries no longer exist. Cleanup is idempotent and never deletes an association while its token entry still exists.
- Owner-approved cleanup policy: daily at 02:00 UTC, OpenIddict token-entry creation-age cutoff of 90 days, and at most 500 orphan association deletions per invocation. A PostgreSQL session advisory lock coordinates replicas. The worker and configuration are implemented on the PR branch; exact-head CI is pending.
- OpenIddict 7.10.1 `PruneAsync` uses token `CreationDate` and its own status/authorization/expiry eligibility rules. This does not guarantee 90 days after a late revocation. The approved 180-day refresh-history and 365-day audit retention policies are not purged by this worker and require separate FK-safe cleanup jobs.
- PR #63 remains Draft/open/unmerged. No production migration execution, deployment or package publication is authorized.


## Approved retention policy and scheduled cleanup — 2026-12-25

- Owner approved a daily cleanup at 02:00 UTC, with a 90-day OpenIddict token-entry creation-age cutoff and at most 500 orphan association rows removed per invocation.
- The issuer implementation uses a PostgreSQL session advisory lock to ensure only one replica performs the scheduled cleanup. Configuration can disable the worker or adjust the schedule/batch/retention, but the retention cutoff cannot be reduced below 90 days.
- OpenIddict 7.10.1 pruning uses token CreationDate and its own eligibility rules. It does not guarantee 90 days after a late revocation; the separate SecurityAuditEvent record is retained for the approved 365-day period once its cleanup is implemented.
- The separately approved 180-day refresh-history and 365-day audit purges are not part of this worker yet. They require dedicated FK-safe cleanup logic and tests.
- The docs-only commit `7558b55bee747ebac452c846d2da2c6be3811e34` passed workflow [#51464822247](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/51464822247). The worker and its tests are later commits and need exact-head CI.
- PR #63 remains Draft/open/unmerged; no production migration, merge or deployment is authorized.

## Retention implementation boundary

The scheduled worker is an operational implementation on the PR #63 branch, not a production rollout. Its exact branch head must pass CI and the branch must be reconciled with `master` before integration. No production migration, merge or deployment is authorized.

## Post-rebase implementation and validation status (2026-12-27)

The implementation remains in Draft PR [#63](https://github.com/marcosbrandi/Auth-Gateway), branch `feature/session-token-entry-associations`, at head `8d64f967eaa67e32e9d63f78401cc05b4372b61a`, rebased onto `master` `2bc0b74c43cd3fa06bad20a12422e8ff9fb219dc`.

- Exact-head workflow [#52189102322](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52189102322) passed: Markdown validation (251 links / 60 files), locked restore, Release build, BFF 32/32, BFF PostgreSQL 24/24, Issuer 62/62 and Issuer Docker image build.
- A read-only technical review examined the association/transaction flow, resource-scoped refresh-family isolation, persisted session liveness, replay and logout scoping, safe diagnostics, migration/model intent and bounded cleanup. No blocker was identified in the reviewed paths. This is not an independent security audit or production-readiness approval.
- The daily 02:00 UTC worker implements the approved 90-day OpenIddict token-creation-age cutoff, bounded to 500 orphan associations per invocation, with a PostgreSQL advisory lock. OpenIddict's own pruning eligibility rules still apply; this is not a 90-day grace period after late revocation.
- The separately approved 180-day refresh-history and 365-day security-audit purges remain unimplemented and require dedicated FK-safe cleanup jobs and tests.
- Earlier status statements in this ADR saying the worker's exact-head CI was pending are historical and are superseded by the validation above.

PR #63 remains Draft/open/unmerged. No production migration execution, merge, deployment or package publication is authorized by this validation record.


## Integration and post-merge validation — 2026-12-27

The accepted ADR-009 (formerly ADR-006 token-entry) implementation is integrated into `master`.

- PR [#63](https://github.com/marcosbrandi/Auth-Gateway/pull/63) merged using a merge commit. Final PR head: `79de13bef6356fe232a5e0b6397e12e994111927`. The merge preserved all 74 PR commits.
- Merge commit and current `master` HEAD: [`6356905643825dbff99f86ee20627ac1506be0d0`](https://github.com/marcosbrandi/Auth-Gateway/commit/6356905643825dbff99f86ee20627ac1506be0d0).
- Exact PR-head validation passed: [workflow #52193960490](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52193960490).
- Exact merge-SHA post-merge validation passed: [Validate master workflow #52196594283](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52196594283). The validate job completed relative Markdown-link validation, product .NET build/tests and Issuer Docker image build successfully.
- Automated source-branch cleanup passed: [workflow #52196795267](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52196795267); a subsequent branch lookup confirmed the source branch is absent.
- The daily token-entry cleanup worker is integrated with a 02:00 UTC default schedule, PostgreSQL advisory lock, 90-day token-creation-age cutoff and maximum 500 orphan-association deletions per invocation. OpenIddict 7.10.1's own pruning eligibility rules apply; this is not a 90-day grace period after late revocation.
- The separately approved 180-day refresh-history and 365-day security-audit purge jobs remain unimplemented and require separate bounded, FK-safe cleanup logic and tests.
- No production migration was executed, no deployment occurred and no NuGet package was published. The static review performed before merge was not an independent security audit or production-readiness approval.

