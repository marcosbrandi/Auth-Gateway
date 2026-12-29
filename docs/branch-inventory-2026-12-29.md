# Auth-Gateway — Remote Branch Inventory (2026-12-29)

**Repository:** [marcosbrandi/Auth-Gateway](https://github.com/marcosbrandi/Auth-Gateway)  
**Inventory date:** 2026-12-29  
**Default branch / reference point:** `master`  
**Exact `master` HEAD at inventory time:** `2691b2e3259532fd563a954472c85be0b5e64856`  
**Method:** Live GitHub remote branch refs cross-checked against all open and closed pull requests and exact-merge-SHA `Validate master` workflow runs. This is a point-in-time snapshot, not a deletion authorization. The snapshot was captured immediately before opening PR #82; that PR's source branch is intentionally not included in the 54-branch count.

## Summary

| Classification | Branches |
|---|---:|
| Default branch | 1 |
| Branches belonging to open PRs | 23 |
| Source branches belonging to merged PRs | 21 |
| Branches belonging to closed, unmerged PRs | 3 |
| Branches without a matching open/closed PR as source | 6 |
| **Total remote branches** | **54** |

## 1. Default branch

| Branch | Exact HEAD |
|---|---|
| `master` | `2691b2e3259532fd563a954472c85be0b5e64856` |

Do not include the default branch in cleanup.

## 2. Open pull requests — retain as active

All 23 branches below belong to open PRs. They are active review/work branches and are not cleanup candidates.

| PR | Branch | Target | Current head SHA | State |
|---:|---|---|---|---|
| [#68](https://github.com/marcosbrandi/Auth-Gateway/pull/68) | `chore/record-batch-query-rule` | master | `287ee4a18de136ce732c3137994c53c4b7de25f4` | Open |
| [#59](https://github.com/marcosbrandi/Auth-Gateway/pull/59) | `test/issuer-openiddict-postgres-atomicity` | master | `d4e6e0a05e2ed5b453fd15acc4802d362db0103a` | Draft |
| [#56](https://github.com/marcosbrandi/Auth-Gateway/pull/56) | `docs/bcl-operational-recovery` | docs/backchannel-logout-delivery-design | `b1f127d2c6f5c9364df58430599d092cb856a896` | Draft; stacked |
| [#55](https://github.com/marcosbrandi/Auth-Gateway/pull/55) | `dependabot/nuget/src/AuthGateway.Issuer/Microsoft.IdentityModel.JsonWebTokens-8.25.0` | master | `ef5cc270b2843f4c9629d9589b57a2dc10cd8dd0` | Open |
| [#54](https://github.com/marcosbrandi/Auth-Gateway/pull/54) | `dependabot/nuget/src/AuthGateway.Infrastructure/multi-2bc1b6e7e3` | master | `0fb93fcc4042b29679b55ec66de3fb768865f969` | Open |
| [#53](https://github.com/marcosbrandi/Auth-Gateway/pull/53) | `dependabot/nuget/src/AuthGateway.Infrastructure/Microsoft.Bcl.Cryptography-11.0.1` | master | `df7b3b530533cc968faa9fc9846661deb095d4b8` | Open |
| [#52](https://github.com/marcosbrandi/Auth-Gateway/pull/52) | `dependabot/nuget/src/AuthGateway.AppHost/Aspire.Hosting.PostgreSQL-17.0.2` | master | `f81f8f457b9f27f2f95f8fc3c74476b6fa810a92` | Open |
| [#51](https://github.com/marcosbrandi/Auth-Gateway/pull/51) | `dependabot/nuget/src/AuthGateway.AppHost/Aspire.Hosting.AppHost-17.0.2` | master | `1cf769a4be9e1f1a237d5e2858e3f85337da3081` | Open |
| [#50](https://github.com/marcosbrandi/Auth-Gateway/pull/50) | `test/provider-uri-policy-connect-boundary` | master | `e14b7c5a928464975ef264a2c07cfc7d2a06cc23` | Open |
| [#49](https://github.com/marcosbrandi/Auth-Gateway/pull/49) | `test/assert-oidc-sid-session-correlation` | master | `b381fcf10a1538107eed714c4a4bafe6f0ba7e40` | Open |
| [#45](https://github.com/marcosbrandi/Auth-Gateway/pull/45) | `docs/backchannel-logout-delivery-design` | master | `6d642ca9e02cfd2c59c4dc3cce35fa2aaa56d61d` | Open |
| [#44](https://github.com/marcosbrandi/Auth-Gateway/pull/44) | `docs/other-providers-future-requirement` | master | `94be08989959c8c3141768bd87e29735592e33ff` | Draft |
| [#42](https://github.com/marcosbrandi/Auth-Gateway/pull/42) | `docs/multi-category-provider-platform` | master | `647ea9328b5d7a448634582cfbb5cdf4732dfec3` | Draft |
| [#41](https://github.com/marcosbrandi/Auth-Gateway/pull/41) | `test/isolate-bff-ef-store-postgres-schema` | master | `29db4215f1b100d24cdaa59aeb8663099e3647e7` | Open |
| [#40](https://github.com/marcosbrandi/Auth-Gateway/pull/40) | `docs/bff-threat-model-code-reconciliation` | master | `c507dfd7dc67ac59a7c9c4361828b03b736ca374` | Open |
| [#39](https://github.com/marcosbrandi/Auth-Gateway/pull/39) | `docs/bff-threat-model-and-key-requirements` | master | `1b07d9b082f72a548da4126f085940a9dd408e5f` | Open |
| [#38](https://github.com/marcosbrandi/Auth-Gateway/pull/38) | `docs/reconcile-project-status-2026-12-16` | master | `c54cd32409b745ad442d97bf69455428a65bdd10` | Open |
| [#37](https://github.com/marcosbrandi/Auth-Gateway/pull/37) | `docs/security-review-pr32-merged-status` | master | `c77ec487b646e9d0221a07d8e11119ae7f6ed286` | Open |
| [#36](https://github.com/marcosbrandi/Auth-Gateway/pull/36) | `test/bff-container-coordinated-backup-restore` | master | `a0eaf89f20eec03fd868234c5d9b1ff9c739786c` | Open |
| [#35](https://github.com/marcosbrandi/Auth-Gateway/pull/35) | `test/bff-container-validation-harness` | master | `eee93907ee0ae2423ed7df69b1c8c931910a721b` | Draft |
| [#34](https://github.com/marcosbrandi/Auth-Gateway/pull/34) | `docs/record-pr33-merge-2026-12-16` | master | `83ed03865481ddeccaf3aed53f42f1153df34edf` | Open |
| [#30](https://github.com/marcosbrandi/Auth-Gateway/pull/30) | `ops/bff-postgresql-validation-plan-2026-12-15` | master | `a3419195026e9ac03e5dc0ac5bdba7f333ee46d1` | Open |
| [#29](https://github.com/marcosbrandi/Auth-Gateway/pull/29) | `docs/record-pr28-merge-2026-12-15` | master | `8a49dacb59e73b5ceb3d9aea2f5904ae153ec5ba` | Open |

## 3. Merged PR source branches still present

A merge does not itself authorize deletion. The adopted cleanup process requires a successful `Validate master` run for the exact merge SHA, a matching source branch/head, and all other lifecycle guards.

### 3.1 Merged into master — validation gate not met

All 19 branches below still exist, but the queried workflow history did not show a successful `Validate master` run for their exact merge SHA. PR #27's matching run (#49577670228) was cancelled. The other listed merge SHAs had no matching run. They are therefore **not eligible** for cleanup under the current workflow.

| PR | Branch | Source head SHA | Merge SHA | Exact merge-SHA validation |
|---:|---|---|---|---|
| #27 | `docs/update-project-memory-2026-12-14` | `a5f2476c9db9affdee0dd5ffefc69b87819460fe` | `1c6e076ea7cc4e8721e355ac61cc9fd6bdf7471a` | Cancelled |
| #20 | `docs/item12-hosting-deferred` | `e7c0a7e55a285dfccb77d4108ed12078868eb610` | `729bbac942340a70c93930031c5ace9913cdec7f` | No matching run |
| #19 | `docs/item11-logical-persistence` | `067de430697c7f6416bcbbc270dac0680430485c` | `44cbfcd467a0ba95339bf26bc37d124630805961` | No matching run |
| #18 | `docs/item10-freeze-hooks` | `88614ca8acc620a482b2013cca40688e95c2e1d9` | `039b74787e1838ea96b7047c31c2f0fc3da4b0fa` | No matching run |
| #15 | `docs/item10-bff-api-principles` | `709346c8c0bb2d5f44fd59ac021c6c770eaf0c4c` | `b4856a3d7e49effc4c15be5c377cf54c1449a62c` | No matching run |
| #14 | `docs/item9-bff-session-refresh-logout` | `e7fd05ed3d5dfe5d7936b18826fc6de05961d546` | `bcc67250b228116df022a79469706e9a1dad87f0` | No matching run |
| #13 | `docs/item8-account-security` | `fe02568688b25efef0b7fd5cd599445404ad4292` | `2428d0e1c82d84ea264ad4f045bf8614fdc907f4` | No matching run |
| #12 | `docs/item7-dynamic-providers` | `0c0fbfabd587840fe94c1c23cb0d36353735f135` | `7696dc24ef620f5e1f6a470bef7867832885877d` | No matching run |
| #11 | `docs/item6-registration-access` | `6ce480bf6b073326e3ec4cb7cf87cf314f6bf341` | `25519a7de2cb0f037de079eee27d464dc532ff87` | No matching run |
| #10 | `docs/item5-client-registration` | `192cc6fc0fccd862a8f3906a9bd2acf9791ce31c` | `17c1be75a734baf8657f55f8c8552928f58ea656` | No matching run |
| #9 | `docs/item4-token-session-lifecycle` | `4e915ebbba3a6ba4b4bfdc59f9b2f84b8cee101b` | `836d1b11980adf533f015da1e4933867650b0778` | No matching run |
| #8 | `docs/spa-client-credentialing` | `a45cbe9cf47c8c440d167788d4634ce391aeb5e9` | `f3a1b98288af47d608404e77d71cedef46dfbd4b` | No matching run |
| #7 | `docs/select-openiddict-issuer-library` | `e3e76ea7f53be83ec1f463839eace28a36e068f6` | `00a2187c8f1c376dd9e7a9412aff61bf3bdb146b` | No matching run |
| #6 | `docs/accept-adr-003-oidc-core` | `f1a0aeb8bec13a4d410737de893dc42c40c927ba` | `4736391b32e79a3a8eeb7ea29f66fcf33248e55f` | No matching run |
| #5 | `docs/security-hardening` | `7a8486327b77f3d8d7dcad1fb1d9893ff6864173` | `6ebdced3686858301b6945a025a64700a3d3ced8` | No matching run |
| #4 | `fix/poc-security-hardening` | `eb731880d5b31163e1dd6d582538a0946a472a14` | `5838d9b2d3bb4568eb6c692c65e1d795b1c332e7` | No matching run |
| #3 | `docs/post-merge-reconciliation` | `e2234ab23c65433a4ae2bed8cf315cda03684d00` | `4a2897d60dba2a4d5a2408ae40c63340c4d8d60c` | No matching run |
| #2 | `docs/add-mit-license` | `7519fa554a6b9625c3fc3c73118ce957d4de8a1d` | `1d0af52d4a5ed2d749ce1b1c4df61780d6e9dd7c` | No matching run |
| #1 | `foundation/identity-architecture` | `08e2767747674db237d7608d1b41983396e24829` | `ca0b31d120c8b69ac82fd6bd1a2e7c1e79eecdf9` | No matching run |

### 3.2 Merged into the POC branch — outside master cleanup

These two source branches were merged into `poc/openiddict-dotnet11`, not `master`. The current cleanup workflow is explicitly scoped to merged PRs targeting `master`, so these branches are outside its scope and remain preserved.

| PR | Source branch | Source head SHA | Merge SHA | Target |
|---:|---|---|---|---|
| #17 | `fix/consumer-sample-ci` | `5ac700f653fb4bc1af223a29a266d39e6c7823c5` | `3210693aee0ec605f98853a91955e4efb0f9eb9b` | `poc/openiddict-dotnet11` |
| #16 | `poc/consumer-sample` | `3efa8ed3ce9f47ef8a978fd4fedbb894a3fac586` | `590e47f3522915a1c078d6ea854e2bb942d1d777` | `poc/openiddict-dotnet11` |

## 4. Closed without merge — preserve for separate assessment

These branches belong to PRs closed without merging. They are not covered by the post-merge cleanup workflow. A separate abandoned-branch assessment and the repository's authorization rules are required before any deletion.

| PR | Branch | Source head SHA | State |
|---:|---|---|---|
| #64 | `feat/issuer-token-session-association` | `d9625cffa6ebe3a5cbdfe0deb3683f3bade4c842` | Closed without merge |
| #58 | `docs/roadmap-2026-12-19` | `2dd523618d8ac9097958d1fc2cdcc639fe157af3` | Closed without merge; superseded |
| #31 | `test/bff-postgresql-provider-validation-2026-12-15` | `3323d36c4b888ceff9d25f2cf0b69216b7e92a71` | Closed without merge |

## 5. No matching open/closed PR as source — retain pending ownership review

These refs have no matching source branch among the repository's open or closed PRs at inventory time. This does not prove they are obsolete; they may be POC bases, backups or validation work.

| Branch | Inventory note |
|---|---|
| `backup/pr63-before-rebase-aeb19238` | Backup reference; preserve unless its purpose and retention are explicitly resolved. |
| `poc/openiddict-dotnet10` | POC/reference branch; preserve pending explicit disposition. |
| `poc/openiddict-dotnet11` | POC integration base for merged PRs #16 and #17; preserve. |
| `test/bff-container-certificate-rollover` | Standalone validation branch; preserve pending ownership/reference review. |
| `test/bff-container-crash-recovery` | Standalone validation branch; preserve pending ownership/reference review. |
| `test/bff-container-refresh-concurrency` | Standalone validation branch; preserve pending ownership/reference review. |

## 6. Cleanup conclusion

- At inventory time, the master workflow required exact merge-SHA validation and checked the merged PR/source head, but it had three local-conformance gaps: no `validation_run_id` for controlled manual backfill, no hourly scheduled backfill, and no explicit protected-branch query. Manual dispatch had no SHA input and therefore skipped all branches. These gaps are recorded in [Auth-Gateway Local Branch Cleanup](governance/LOCAL-BRANCH-CLEANUP.md).
- PR #81 is the verified example in this inventory period: `Validate master` [#52340065084](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52340065084) passed on `2691b2e3259532fd563a954472c85be0b5e64856`; cleanup [#52340419551](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52340419551) succeeded; the source branch is absent.
- PR #82 includes a remediation proposal for the three workflow gaps: required `validation_run_id`, hourly bounded backfill, explicit protected-branch checks, long-lived branch exclusions and serialized cleanup. This is proposed branch content until PR #82 passes exact-head CI and is merged; the current `master` workflow remains unchanged until then.
- The remaining merged-to-master branches do not meet the exact-SHA validation gate in the available workflow evidence. Do not manually delete them or attempt to bypass the gate.
- Closed-unmerged branches and standalone refs require separate assessment. Open PR branches remain active.
- **No branch deletion was performed as part of this inventory.**

## 7. Normative reference

Follow the adopted [Repo-Governance v1.5.0](https://github.com/marcosbrandi/Repo-Governance/tree/40defd73fb4fbb11e5aa0f53969fd5989dab745b), especially [Branch Lifecycle](https://github.com/marcosbrandi/Repo-Governance/blob/40defd73fb4fbb11e5aa0f53969fd5989dab745b/docs/governance/BRANCH-LIFECYCLE.md). A merge alone does not make a branch eligible for deletion; successful post-merge validation on the exact resulting target SHA is required.
