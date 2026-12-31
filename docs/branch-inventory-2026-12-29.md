## Live branch snapshot — rechecked 2026-12-31 against exact master SHA

**Master HEAD at inventory refresh:** `25793ff1381c7bad9dd8188593ccb90bf133a77a` (PR #111 merge).  
**Canonical implementation baseline:** `933777a1af401d76bc7cb84f0112df279f8f9870`; code-bearing implementation SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` passed full validation #912.  
**PR #111:** merged at `25793ff1381c7bad9dd8188593ccb90bf133a77a`; exact post-merge docs-only validation [#946](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/53005504025) succeeded.  
**Remote branch count:** **40** (1 default + 39 work branches).  
**Open PRs:** **27**; all 27 have matching remote head refs.  
**Unmatched refs:** **12**; all compared against exact master SHA above and preserved.  
**Protected refs:** `master` and `poc/openiddict-dotnet11`; the other 38 refs are reported unprotected.

| Current classification | Count | Treatment |
|---|---:|---|
| Default branch | 1 | Retain; never a cleanup target. |
| Branches associated with open PRs | 27 | Active; retain, including Draft and stacked PRs. |
| Branches without an open PR | 12 | Individually compared with exact master below; all preserved. |
| **Total** | **40** | |

### Twelve branches without an open PR — exact comparison and disposition

All twelve unmatched refs were compared against exact master SHA `25793ff1381c7bad9dd8188593ccb90bf133a77a`. Ahead/behind values are commit-graph metadata only; they are not deletion authorization. All twelve remain preserved.

| Branch | Exact HEAD | Ahead | Behind | Protected | Disposition |
|---|---|---:|---:|---:|---|
| `audit/p4-bff-source-mapping-2026-12-31` | `1b4047784ce1e212a9c7ce5e2a3008cb300b4d10` | 6 | 2 | No | Preserve; closed duplicate of merged PR #108; no manual deletion. |
| `audit/p6-other-providers-source-mapping-2026-12-31` | `d77265df0530f0892914251181c9e07ba2baae45` | 13 | 1 | No | Preserve; closed superseded PR #113; replacement PR #114 remains open on a separate branch. |
| `docs/close-out-pr100-and-execution-plan-state-2026-12-31` | `3e55cec23979026f9efe2f8d4b064aa56ea3fe5b` | 12 | 9 | No | Preserve; unassociated documentation work; owner disposition pending. |
| `docs/roadmap-2026-12-19` | `2dd523618d8ac9097958d1fc2cdcc639fe157af3` | 74 | 241 | No | Preserve; PR #58 closed without merge; historical roadmap work. |
| `fix/consumer-sample-ci` | `5ac700f653fb4bc1af223a29a266d39e6c7823c5` | 355 | 442 | No | Preserve; PR #17 merged into POC branch, not master. |
| `fix/poc-security-hardening` | `eb731880d5b31163e1dd6d582538a0946a472a14` | 348 | 442 | No | Preserve; PR #4 merged into POC branch, not master. |
| `poc/consumer-sample` | `3efa8ed3ce9f47ef8a978fd4fedbb894a3fac586` | 353 | 442 | No | Preserve; PR #16 merged into POC branch, not master. |
| `poc/openiddict-dotnet10` | `fa1a2ddefe979c9453bdb2b7ee101b95bbb4647a` | 1 | 442 | No | Preserve; standalone POC ref. |
| `poc/openiddict-dotnet11` | `3210693aee0ec605f98853a91955e4efb0f9eb9b` | 356 | 442 | Yes | Preserve; protected POC integration base. |
| `test/bff-container-certificate-rollover` | `2a1976491eb94851f2745ff1cdd050ad660593cc` | 59 | 247 | No | Preserve; unassociated test work. |
| `test/bff-container-crash-recovery` | `49c36a095178900f29601a7bf3ae2df629875bf2` | 50 | 247 | No | Preserve; unassociated test work. |
| `test/bff-container-refresh-concurrency` | `9680f0183767226f0da150eb6142a6d8aa2477d0` | 36 | 247 | No | Preserve; unassociated test work. |

### Branches associated with open PRs

All branches below are active and must be retained while their PRs remain open. PR #56 is stacked on PR #45 rather than targeting master directly.

| PR | Branch | Target | Head SHA | State |
|---:|---|---|---|---|
| [#92](https://github.com/marcosbrandi/A### Branches associated with open PRs

All 27 branches below are active and must be retained while their PRs remain open. PR #56 is stacked on PR #45; PR #114 is stacked on PR #110; PR #115 is stacked on PR #114.

| PR | Branch | Target | Head SHA | State |
|---:|---|---|---|---|
| [#115](https://github.com/marcosbrandi/Auth-Gateway/pull/115) | `audit/p7-release-adoption-source-mapping-2026-12-31` | `audit/p6-other-providers-source-mapping-2026-12-31-v2` | `834115ce235c0af408379aec26defa37eda2a8e0` | Open |
| [#114](https://github.com/marcosbrandi/Auth-Gateway/pull/114) | `audit/p6-other-providers-source-mapping-2026-12-31-v2` | `audit/p5-resilience-ops-source-mapping-2026-12-31` | `8c57fcc9947b6887e2f7d3d143883e8a9a4e18c4` | Open |
| [#112](https://github.com/marcosbrandi/Auth-Gateway/pull/112) | `docs/maanfee-template-2026-12-31` | `master` | `7e9d17d1e49cf4f1b6cec9d6391bca04b0607892` | Open |
| [#110](https://github.com/marcosbrandi/Auth-Gateway/pull/110) | `audit/p5-resilience-ops-source-mapping-2026-12-31` | `master` | `3ff82147ab96cd3a33c912da2f050d9a2959fe20` | Open |
| [#92](https://github.com/marcosbrandi/Auth-Gateway/pull/92) | `docs/consolidated-audit-alignment-plan-2026-12-29` | `master` | `3b24824d615989d5f46f7cbc8fb511ff3f590a4c` | Draft |
| [#68](https://github.com/marcosbrandi/Auth-Gateway/pull/68) | `chore/record-batch-query-rule` | `master` | `287ee4a18de136ce732c3137994c53c4b7de25f4` | Open |
| [#59](https://github.com/marcosbrandi/Auth-Gateway/pull/59) | `test/issuer-openiddict-postgres-atomicity` | `master` | `d4e6e0a05e2ed5b453fd15acc4802d362db0103a` | Draft |
| [#56](https://github.com/marcosbrandi/Auth-Gateway/pull/56) | `docs/bcl-operational-recovery` | `docs/backchannel-logout-delivery-design` | `b1f127d2c6f5c9364df58430599d092cb856a896` | Draft |
| [#55](https://github.com/marcosbrandi/Auth-Gateway/pull/55) | `dependabot/nuget/src/AuthGateway.Issuer/Microsoft.IdentityModel.JsonWebTokens-8.25.0` | `master` | `ef5cc270b2843f4c9629d9589b57a2dc10cd8dd0` | Open |
| [#54](https://github.com/marcosbrandi/Auth-Gateway/pull/54) | `dependabot/nuget/src/AuthGateway.Infrastructure/multi-2bc1b6e7e3` | `master` | `0fb93fcc4042b29679b55ec66de3fb768865f969` | Open |
| [#53](https://github.com/marcosbrandi/Auth-Gateway/pull/53) | `dependabot/nuget/src/AuthGateway.Infrastructure/Microsoft.Bcl.Cryptography-11.0.1` | `master` | `df7b3b530533cc968faa9fc9846661deb095d4b8` | Open |
| [#52](https://github.com/marcosbrandi/Auth-Gateway/pull/52) | `dependabot/nuget/src/AuthGateway.AppHost/Aspire.Hosting.PostgreSQL-17.0.2` | `master` | `f81f8f457b9f27f2f95f8fc3c74476b6fa810a92` | Open |
| [#51](https://github.com/marcosbrandi/Auth-Gateway/pull/51) | `dependabot/nuget/src/AuthGateway.AppHost/Aspire.Hosting.AppHost-17.0.2` | `master` | `1cf769a4be9e1f1a237d5e2858e3f85337da3081` | Open |
| [#50](https://github.com/marcosbrandi/Auth-Gateway/pull/50) | `test/provider-uri-policy-connect-boundary` | `master` | `e14b7c5a928464975ef264a2c07cfc7d2a06cc23` | Open |
| [#49](https://github.com/marcosbrandi/Auth-Gateway/pull/49) | `test/assert-oidc-sid-session-correlation` | `master` | `b381fcf10a1538107eed714c4a4bafe6f0ba7e40` | Open |
| [#45](https://github.com/marcosbrandi/Auth-Gateway/pull/45) | `docs/backchannel-logout-delivery-design` | `master` | `6d642ca9e02cfd2c59c4dc3cce35fa2aaa56d61d` | Open |
| [#44](https://github.com/marcosbrandi/Auth-Gateway/pull/44) | `docs/other-providers-future-requirement` | `master` | `94be08989959c8c3141768bd87e29735592e33ff` | Draft |
| [#42](https://github.com/marcosbrandi/Auth-Gateway/pull/42) | `docs/multi-category-provider-platform` | `master` | `647ea9328b5d7a448634582cfbb5cdf4732dfec3` | Draft |
| [#41](https://github.com/marcosbrandi/Auth-Gateway/pull/41) | `test/isolate-bff-ef-store-postgres-schema` | `master` | `29db4215f1b100d24cdaa59aeb8663099e3647e7` | Open |
| [#40](https://github.com/marcosbrandi/Auth-Gateway/pull/40) | `docs/bff-threat-model-code-reconciliation` | `master` | `c507dfd7dc67ac59a7c9c4361828b03b736ca374` | Open |
| [#39](https://github.com/marcosbrandi/Auth-Gateway/pull/39) | `docs/bff-threat-model-and-key-requirements` | `master` | `1b07d9b082f72a548da4126f085940a9dd408e5f` | Open |
| [#38](https://github.com/marcosbrandi/Auth-Gateway/pull/38) | `docs/reconcile-project-status-2026-12-16` | `master` | `c54cd32409b745ad442d97bf69455428a65bdd10` | Open |
| [#37](https://github.com/marcosbrandi/Auth-Gateway/pull/37) | `docs/security-review-pr32-merged-status` | `master` | `c77ec487b646e9d0221a07d8e11119ae7f6ed286` | Open |
| [#36](https://github.com/marcosbrandi/Auth-Gateway/pull/36) | `test/bff-container-coordinated-backup-restore` | `master` | `a0eaf89f20eec03fd868234c5d9b1ff9c739786c` | Open |
| [#35](https://github.com/marcosbrandi/Auth-Gateway/pull/35) | `test/bff-container-validation-harness` | `master` | `eee93907ee0ae2423ed7df69b1c8c931910a721b` | Draft |
| [#34](https://github.com/marcosbrandi/Auth-Gateway/pull/34) | `docs/record-pr33-merge-2026-12-16` | `master` | `83ed03865481ddeccaf3aed53f42f1153df34edf` | Open |
| [#30](https://github.com/marcosbrandi/Auth-Gateway/pull/30) | `ops/bff-postgresql-validation-plan-2026-12-15` | `master` | `a3419195026e9ac03e5dc0ac5bdba7f333ee46d1` | Open |
| [#29](https://github.com/marcosbrandi/Auth-Gateway/pull/29) | `docs/record-pr28-merge-2026-12-15` | `master` | `8a49dacb59e73b5ceb3d9aea2f5904ae153ec5ba` | Open |

n. Follow Repo-Governance v1.5.0 `docs/governance/BRANCH-LIFECYCLE.md`: exact target-commit post-merge validation, merged-PR/source identity, protected/retained exclusions and cleanup workflow evidence are required.
- Branch comparisons are commit-graph metadata, not proof that any branch's work is obsolete or safe to remove.

---


# Auth-Gateway — Remote Branch Inventory (2026-12-29)

**Historical detail:** the sections below preserve the pre-PR #84, 55-ref inventory capture. Use the current live snapshot above for current branch counts and dispositions.

## 1. Default and protected branches

| Branch | Exact HEAD | Protected | Treatment |
|---|---|---:|---|
| `master` | `00f3dfc9de9dd9d16ff81c7915a1270b32326ce1` | Yes | Canonical integration branch; never a cleanup target. |
| `poc/openiddict-dotnet11` | `3210693aee0ec605f98853a91955e4efb0f9eb9b` | Yes | Retained POC integration base; outside the master-only cleanup path. |

GitHub reported these two refs as protected. The other 53 current refs were reported unprotected; open PR branches and other retained refs must still be preserved regardless of their protection flag.

## 2. Open pull requests — retain as active

All 24 branches below belong to open PRs. They remain active and are not cleanup candidates merely because they are unprotected.

| PR | Branch | Target | Head SHA at inventory capture | State |
|---:|---|---|---|---|
| [#84](https://github.com/marcosbrandi/Auth-Gateway/pull/84) | `chore/cleanup-reviewed-branches-2026-12-29` | master | `754dde9325b3d808181c469e4e4776e6122d5651` | Open; owner-reviewed abandoned-branch cleanup automation |
| [#68](https://github.com/marcosbrandi/Auth-Gateway/pull/68) | `chore/record-batch-query-rule` | master | `287ee4a18de136ce732c3137994c53c4b7de25f4` | Open |
| [#59](https://github.com/marcosbrandi/Auth-Gateway/pull/59) | `test/issuer-openiddict-postgres-atomicity` | master | `d4e6e0a05e2ed5b453fd15acc4802d362db0103a` | Draft |
| [#56](https://github.com/marcosbrandi/Auth-Gateway/pull/56) | `docs/bcl-operational-recovery` | `docs/backchannel-logout-delivery-design` | `b1f127d2c6f5c9364df58430599d092cb856a896` | Draft; stacked on PR #45; no exact-head CI |
| [#55](https://github.com/marcosbrandi/Auth-Gateway/pull/55) | `dependabot/nuget/src/AuthGateway.Issuer/Microsoft.IdentityModel.JsonWebTokens-8.25.0` | master | `ef5cc270b2843f4c9629d9589b57a2dc10cd8dd0` | Open |
| [#54](https://github.com/marcosbrandi/Auth-Gateway/pull/54) | `dependabot/nuget/src/AuthGateway.Infrastructure/multi-2bc1b6e7e3` | master | `0fb93fcc4042b29679b55ec66de3fb768865f969` | Open |
| [#53](https://github.com/marcosbrandi/Auth-Gateway/pull/53) | `dependabot/nuget/src/AuthGateway.Infrastructure/Microsoft.Bcl.Cryptography-11.0.1` | master | `df7b3b530533cc968faa9fc9846661deb095d4b8` | Open |
| [#52](https://github.com/marcosbrandi/Auth-Gateway/pull/52) | `dependabot/nuget/src/AuthGateway.AppHost/Aspire.Hosting.PostgreSQL-17.0.2` | master | `f81f8f457b9f27f2f95f8fc3c74476b6fa810a92` | Open |
| [#51](https://github.com/marcosbrandi/Auth-Gateway/pull/51) | `dependabot/nuget/src/AuthGateway.AppHost/Aspire.Hosting.AppHost-17.0.2` | master | `1cf769a4be9e1f1a237d5e2858e3f85337da3081` | Open |
| [#50](https://github.com/marcosbrandi/Auth-Gateway/pull/50) | `test/provider-uri-policy-connect-boundary` | master | `e14b7c5a928464975ef264a2c07cfc7d2a06cc23` | Open |
| [#49](https://github.com/marcosbrandi/Auth-Gateway/pull/49) | `test/assert-oidc-sid-session-correlation` | master | `b381fcf10a1538107eed714c4a4bafe6f0ba7e40` | Open |
| [#45](https://github.com/marcosbrandi/Auth-Gateway/pull/45) | `docs/backchannel-logout-delivery-design` | master | `6d642ca9e02cfd2c59c4dc3cce35fa2aaa56d61d` | Open; latest head validation passed |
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

## 3. Merged PR source branch disposition

A merge does not itself authorize deletion. Repo-Governance requires a successful post-merge validation on the exact resulting target-branch SHA, verified PR/source identity, and all protection/retention checks.

### 3.1 Merged into master and automatically cleaned after exact-SHA validation

PRs #82 and #83 are the newly integrated master-target PRs whose source branches were removed in this inventory cycle.

| PR | Source branch | PR head SHA | Merge SHA | Post-merge validation | Cleanup evidence |
|---:|---|---|---|---|---|
| #82 | `docs/reconcile-pr81-master-2026-12-29` | `e97f2dab32d420b1070e2cff48944fcb444079d7` | `be9626e67257ea0f0e05c5e67c3816e836c5f590` | [Validate master #52529624869](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529624869) — success on exact merge SHA | [Cleanup #52529760029](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529760029) — success; live branch lookup confirms absent |
| #83 | `docs/record-pr82-post-merge-validation-2026-12-29` | `bc01e15d02f1803b4fe92cae10c02bd622f08ea7` | `00f3dfc9de9dd9d16ff81c7915a1270b32326ce1` | [Validate master #52533034742](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52533034742) — success on exact merge SHA | [Cleanup #52533160549](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52533160549) — success; live branch lookup confirms absent |

### 3.2 Merged into master — 18 remaining source refs lack exact-SHA validation

There are 18 current source refs for PRs merged into `master`. All 18 were checked against the Actions run history by their full merge SHA. PR #27 has one matching `Validate master` push run, but it was cancelled; the other 17 have no matching run. Therefore none of these 18 branches is currently eligible for cleanup.

| PR | Branch | Source head SHA | Merge SHA | Exact merge-SHA validation |
|---:|---|---|---|---|
| #27 | `docs/update-project-memory-2026-12-14` | `a5f2476c9db9affdee0dd5ffefc69b87819460fe` | `1c6e076ea7cc4e8721e355ac61cc9fd6bdf7471a` | Cancelled; run [#49577670228](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49577670228) |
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
| #3 | `docs/post-merge-reconciliation` | `e2234ab23c65433a4ae2bed8cf315cda03684d00` | `4a2897d60dba2a4d5a2408ae40c63340c4d8d60c` | No matching run |
| #2 | `docs/add-mit-license` | `7519fa554a6b9625c3fc3c73118ce957d4de8a1d` | `1d0af52d4a5ed2d749ce1b1c4df61780d6e9dd7c` | No matching run |
| #1 | `foundation/identity-architecture` | `08e2767747674db237d7608d1b41983396e24829` | `ca0b31d120c8b69ac82fd6bd1a2e7c1e79eecdf9` | No matching run |

### 3.3 Merged into the POC branch — outside master cleanup

These three source branches were merged into `poc/openiddict-dotnet11`, not `master`. The current cleanup workflow is master-only. The POC target is protected and all three source refs remain present.

| PR | Source branch | Source head SHA | Merge SHA | Target |
|---:|---|---|---|---|
| #17 | `fix/consumer-sample-ci` | `5ac700f653fb4bc1af223a29a266d39e6c7823c5` | `3210693aee0ec605f98853a91955e4efb0f9eb9b` | `poc/openiddict-dotnet11` |
| #16 | `poc/consumer-sample` | `3efa8ed3ce9f47ef8a978fd4fedbb894a3fac586` | `590e47f3522915a1c078d6ea854e2bb942d1d777` | `poc/openiddict-dotnet11` |
| #4 | `fix/poc-security-hardening` | `eb731880d5b31163e1dd6d582538a0946a472a14` | `5838d9b2d3bb4568eb6c692c65e1d795b1c332e7` | `poc/openiddict-dotnet11` |

## 4. Closed without merge — reviewed disposition

These branches belong to PRs closed without merging. They are outside the merged-branch cleanup workflow and require the separate reviewed-abandoned process. PRs #31 and #64 are allowlisted candidates in proposed PR #84; PR #58 remains explicitly retained.

| PR | Branch | Source head SHA | State |
|---:|---|---|---|
| #64 | `feat/issuer-token-session-association` | `d9625cffa6ebe3a5cbdfe0deb3683f3bade4c842` | Candidate: duplicate of merged PR #63; owner-authored closure note; proposed cleanup in PR #84 |
| #58 | `docs/roadmap-2026-12-19` | `2dd523618d8ac9097958d1fc2cdcc639fe157af3` | Explicitly retained by prior owner-authored decision; do not delete |
| #31 | `test/bff-postgresql-provider-validation-2026-12-15` | `3323d36c4b888ceff9d25f2cf0b69216b7e92a71` | Candidate: five tests ported into merged PR #32; exact merge-SHA validation passed; proposed cleanup in PR #84 |

## 5. No matching PR as source — reviewed disposition

These six refs have no matching source branch among the repository's open or closed PRs. The PR #63 pre-rebase backup is a cleanup candidate after PR #63's successful merge validation; all POC bases and standalone test references remain preserved.

| Branch | Exact HEAD | Inventory note |
|---|---|---|
| `backup/pr63-before-rebase-aeb19238` | `aeb19238d7b15e1040dce4ab653d4dfa599ebf29` | Candidate: pre-rebase safety backup for merged and exact-SHA-validated PR #63; proposed cleanup in PR #84. |
| `poc/openiddict-dotnet10` | `fa1a2ddefe979c9453bdb2b7ee101b95bbb4647a` | POC/reference branch; preserve pending explicit disposition. |
| `poc/openiddict-dotnet11` | `3210693aee0ec605f98853a91955e4efb0f9eb9b` | Protected POC integration base for PRs #4, #16 and #17; preserve. |
| `test/bff-container-certificate-rollover` | `2a1976491eb94851f2745ff1cdd050ad660593cc` | Standalone validation branch; preserve pending ownership/reference review. |
| `test/bff-container-crash-recovery` | `49c36a095178900f29601a7bf3ae2df629875bf2` | Standalone validation branch; preserve pending ownership/reference review. |
| `test/bff-container-refresh-concurrency` | `9680f0183767226f0da150eb6142a6d8aa2477d0` | Standalone validation branch; preserve pending ownership/reference review. |

## 6. Cleanup and governance conclusion

- The master cleanup workflow now follows the adopted Repo-Governance v1.5.0 lifecycle: required `validation_run_id` for manual dispatch, hourly bounded backfill, exact validation workflow/repository/default-branch/SHA checks, unique merged-PR association, protected/retained-branch exclusions, unchanged source-head verification, least-privilege permissions and serialized execution.
- PR #82 merged at `be9626e67257ea0f0e05c5e67c3816e836c5f590`. Exact PR-head validation [#52529298570](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529298570) passed; exact post-merge validation [#52529624869](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529624869) passed on the merge SHA. The cleanup workflow [#52529760029](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529760029) succeeded, and the source branch `docs/reconcile-pr81-master-2026-12-29` was confirmed absent by a subsequent live branch lookup.
- The PR #84-open inventory contains 55 refs: 1 default branch, 24 open-PR branches, 18 merged-to-master source refs without exact-SHA validation, 3 POC-target merged source refs, 3 closed-unmerged PR refs and 6 unmatched refs. The 18 remaining source branches for PRs merged into `master` are not eligible on the evidence inspected: PR #27's matching validation was cancelled and the other 17 have no matching successful exact-merge-SHA run. They remain preserved.
- The three POC-target branches remain outside the master cleanup path. PR #58 is explicitly retained. PR #31, PR #64 and the PR #63 pre-rebase backup are the only candidates allowlisted in proposed PR #84; they have not yet been deleted. The remaining unmatched POC/test refs remain preserved.
- PR #83's source branch was deleted by the successful automated merged-branch workflow [#52533160549](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52533160549); live branch lookup confirmed it absent.
- The proposed abandoned-branch workflow in PR #84 uses an exact-ref allowlist, source/replacement PR identity checks, exact replacement merge-SHA validation, no-open-PR verification, protection checks and unchanged branch-tip verification. It has not yet run.
- No branch was deleted manually. Work-branch deletion remains exclusively workflow-driven; branches outside an approved workflow and its exact eligibility checks are preserved.

## 7. Normative reference

Follow the adopted [Repo-Governance v1.5.0](https://github.com/marcosbrandi/Repo-Governance/tree/40defd73fb4fbb11e5aa0f53969fd5989dab745b), especially [Branch Lifecycle](https://github.com/marcosbrandi/Repo-Governance/blob/40defd73fb4fbb11e5aa0f53969fd5989dab745b/docs/governance/BRANCH-LIFECYCLE.md). A merge alone does not make a branch eligible for deletion; successful post-merge validation on the exact resulting target SHA is required.


### Closed PR reconciliation — 2026-12-30

A fresh GitHub API query returned 64 closed pull requests: 61 merged and 3 closed without merge.

| Closed without merge | Source branch | Current ref state | Treatment |
|---:|---|---|---|
| [#31](https://github.com/marcosbrandi/Auth-Gateway/pull/31) | `test/bff-postgresql-provider-validation-2026-12-15` | Absent from the live 35-ref listing | Previously removed by the reviewed abandoned-branch automation in PR #84; no manual deletion. |
| [#64](https://github.com/marcosbrandi/Auth-Gateway/pull/64) | `feat/issuer-token-session-association` | Absent from the live 35-ref listing | Previously removed by the reviewed abandoned-branch automation in PR #84; no manual deletion. |
| [#58](https://github.com/marcosbrandi/Auth-Gateway/pull/58) | `docs/roadmap-2026-12-19` | Present in the live listing | Preserve; closed-unmerged documentation work remains available for reference. |

The other 61 closed PRs report a merge commit. Their source refs are either absent after the adopted automated cleanup or are separately classified as POC/retained refs in the inventory above. A closed PR alone is not a deletion instruction.


## 8. Live inventory addendum — 2026-12-30 after PR #94

A subsequent GitHub API snapshot after opening dependency-remediation PR #94 returned **37 remote refs and 27 open PRs**. The previous complete classification remains the 35-ref/25-open-PR snapshot recorded above; this addendum records the only newly introduced ref in this work session:

| Branch | Exact HEAD | PR state/base | Disposition |
|---|---|---|---|
| `fix/yamldotnet-18.1.2-apphost-advisory` | `9d8caf990f93589d67fba140a8562b11cc6d6ce6` | PR #94 open/Draft, targeting `master` at `aead010f0797fc9750229ea8a6c3970a0564f342` | Retain while PR is open; no cleanup or deletion is authorized. |
| `fix/efcore-obsolete-api-and-test-nullability` | `53c3f9344f6ea45284d698fb6a2842ca7974085c` | PR #95 open/Draft, targeting `master` at `aead010f0797fc9750229ea8a6c3970a0564f342` | Retain while PR is open; exact-head validation in progress. |

The nine refs without an open PR are unchanged from the preceding snapshot. This is a time-bound count, not a fresh ahead/behind or protection audit of every ref. No branch was deleted or allowlisted by this addendum.


## 9. Live inventory after PR #94 and #95 automated cleanup — 2026-12-31

The current GitHub snapshot is **34 refs**: 1 default `master`, 24 branches associated with open PRs, and 9 refs without an open PR. All 24 open PRs have matching remote head branches. The nine unmatched refs and their ahead/behind counts are shown in the live table above, compared against exact master SHA `933777a1af401d76bc7cb84f0112df279f8f9870`. `master` and `poc/openiddict-dotnet11` are protected; the other 32 refs are reported unprotected. All nine unmatched refs remain preserved; no deletion is proposed.

- PR #94 merged at `6d3fa6cfa62e5fb0beace3256390a5c97d881b2f`; exact post-merge validation [#911](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877647304) passed; automated cleanup [#203](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877891976) succeeded and `fix/yamldotnet-18.1.2-apphost-advisory` was confirmed absent.
- PR #95 merged at `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`; exact post-merge validation [#912](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877995301) passed; automated cleanup [#204](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52878243929) succeeded and `fix/efcore-obsolete-api-and-test-nullability` was confirmed absent.
- No manual branch deletion occurred. No unmatched branch was added to a cleanup allowlist.


## 10. Live inventory after PR #93 integration and automated cleanup — 2026-12-31

The current GitHub snapshot is **34 refs**: 1 default `master`, 24 branches associated with open PRs, and 9 refs without an open PR. All 24 open PRs have matching remote head branches. The nine unmatched refs and their ahead/behind counts above were re-compared against exact master SHA `c03aac153f558a8de2b2642012f46985ea5eacd1`; all remain preserved. `master` and `poc/openiddict-dotnet11` are protected; the other 32 refs are reported unprotected.

- PR #93 merged at `933777a1af401d76bc7cb84f0112df279f8f9870`; exact post-merge validation [#914](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52878843540) passed; automated cleanup [#206](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52878905139) succeeded and `docs/consolidated-audit-alignment-plan` was confirmed absent.
- PR #94 merged at `6d3fa6cfa62e5fb0beace3256390a5c97d881b2f`; exact validation #911 and cleanup #203 succeeded; its source branch is absent.
- PR #95 merged at `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`; exact validation #912 and cleanup #204 succeeded; its source branch is absent.
- No manual branch deletion occurred. No unmatched branch was added to a cleanup allowlist.### Cleanup conclusion

- No unmatched branch is approved for deletion by this inventory.
- All 12 branches without an open PR remain preserved; their dispositions are recorded individually above.
- All 27 open-PR branches remain active and retained, including stacked audit PRs #110, #114 and #115.
- PR #109/#113 are closed duplicate/superseded PRs; their branches remain preserved as unmatched refs. No manual deletion was performed.
- Do not perform manual deletion. Follow Repo-Governance v1.5.0 `docs/governance/BRANCH-LIFECYCLE.md`: exact target-commit post-merge validation, merged-PR/source identity, protected/retained exclusions and cleanup workflow evidence are required.
- Branch comparisons are commit-graph metadata, not proof that any branch's work is obsolete or safe to remove.

---|---:|---|
| Default branch | 1 | Retain; never a cleanup target. |
| Branches associated with open PRs | 27 | Active; retain, including Draft and stacked PRs. |
| Branches without an open PR | 12 | Individually compared with exact master below; all preserved. |
| **Total** | **40** | |

### Twelve branches without an open PR — exact comparison and disposition

All twelve unmatched refs were compared against exact master SHA `25793ff1381c7bad9dd8188593ccb90bf133a77a`. Ahead/behind values are commit-graph metadata only; they are not deletion authorization. All twelve remain preserved.

| Branch | Exact HEAD | Ahead | Behind | Protected | Disposition |
|---|---|---:|---:|---:|---|
| `audit/p4-bff-source-mapping-2026-12-31` | `1b4047784ce1e212a9c7ce5e2a3008cb300b4d10` | 6 | 2 | No | Preserve; closed duplicate of merged PR #108; no manual deletion. |
| `audit/p6-other-providers-source-mapping-2026-12-31` | `d77265df0530f0892914251181c9e07ba2baae45` | 13 | 1 | No | Preserve; closed superseded PR #113; replacement PR #114 remains open on a separate branch. |
| `docs/close-out-pr100-and-execution-plan-state-2026-12-31` | `3e55cec23979026f9efe2f8d4b064aa56ea3fe5b` | 12 | 9 | No | Preserve; unassociated documentation work; owner disposition pending. |
| `docs/roadmap-2026-12-19` | `2dd523618d8ac9097958d1fc2cdcc639fe157af3` | 74 | 241 | No | Preserve; PR #58 closed without merge; historical roadmap work. |
| `fix/consumer-sample-ci` | `5ac700f653fb4bc1af223a29a266d39e6c7823c5` | 355 | 442 | No | Preserve; PR #17 merged into POC branch, not master. |
| `fix/poc-security-hardening` | `eb731880d5b31163e1dd6d582538a0946a472a14` | 348 | 442 | No | Preserve; PR #4 merged into POC branch, not master. |
| `poc/consumer-sample` | `3efa8ed3ce9f47ef8a978fd4fedbb894a3fac586` | 353 | 442 | No | Preserve; PR #16 merged into POC branch, not master. |
| `poc/openiddict-dotnet10` | `fa1a2ddefe979c9453bdb2b7ee101b95bbb4647a` | 1 | 442 | No | Preserve; standalone POC ref. |
| `poc/openiddict-dotnet11` | `3210693aee0ec605f98853a91955e4efb0f9eb9b` | 356 | 442 | Yes | Preserve; protected POC integration base. |
| `test/bff-container-certificate-rollover` | `2a1976491eb94851f2745ff1cdd050ad660593cc` | 59 | 247 | No | Preserve; unassociated test work. |
| `test/bff-container-crash-recovery` | `49c36a095178900f29601a7bf3ae2df629875bf2` | 50 | 247 | No | Preserve; unassociated test work. |
| `test/bff-container-refresh-concurrency` | `9680f0183767226f0da150eb6142a6d8aa2477d0` | 36 | 247 | No | Preserve; unassociated test work. |

### Branches associated with open PRs

All branches below are active and must be retained while their PRs remain open. PR #56 is stacked on PR #45 rather than targeting master directly.

| PR | Branch | Target | Head SHA | State |
|---:|---|---|---|---|
| [#92](https://github.com/marcosbrandi/A### Branches associated with open PRs

All 27 branches below are active and must be retained while their PRs remain open. PR #56 is stacked on PR #45; PR #114 is stacked on PR #110; PR #115 is stacked on PR #114.

| PR | Branch | Target | Head SHA | State |
|---:|---|---|---|---|
| [#115](https://github.com/marcosbrandi/Auth-Gateway/pull/115) | `audit/p7-release-adoption-source-mapping-2026-12-31` | `audit/p6-other-providers-source-mapping-2026-12-31-v2` | `834115ce235c0af408379aec26defa37eda2a8e0` | Open |
| [#114](https://github.com/marcosbrandi/Auth-Gateway/pull/114) | `audit/p6-other-providers-source-mapping-2026-12-31-v2` | `audit/p5-resilience-ops-source-mapping-2026-12-31` | `8c57fcc9947b6887e2f7d3d143883e8a9a4e18c4` | Open |
| [#112](https://github.com/marcosbrandi/Auth-Gateway/pull/112) | `docs/maanfee-template-2026-12-31` | `master` | `7e9d17d1e49cf4f1b6cec9d6391bca04b0607892` | Open |
| [#110](https://github.com/marcosbrandi/Auth-Gateway/pull/110) | `audit/p5-resilience-ops-source-mapping-2026-12-31` | `master` | `3ff82147ab96cd3a33c912da2f050d9a2959fe20` | Open |
| [#92](https://github.com/marcosbrandi/Auth-Gateway/pull/92) | `docs/consolidated-audit-alignment-plan-2026-12-29` | `master` | `3b24824d615989d5f46f7cbc8fb511ff3f590a4c` | Draft |
| [#68](https://github.com/marcosbrandi/Auth-Gateway/pull/68) | `chore/record-batch-query-rule` | `master` | `287ee4a18de136ce732c3137994c53c4b7de25f4` | Open |
| [#59](https://github.com/marcosbrandi/Auth-Gateway/pull/59) | `test/issuer-openiddict-postgres-atomicity` | `master` | `d4e6e0a05e2ed5b453fd15acc4802d362db0103a` | Draft |
| [#56](https://github.com/marcosbrandi/Auth-Gateway/pull/56) | `docs/bcl-operational-recovery` | `docs/backchannel-logout-delivery-design` | `b1f127d2c6f5c9364df58430599d092cb856a896` | Draft |
| [#55](https://github.com/marcosbrandi/Auth-Gateway/pull/55) | `dependabot/nuget/src/AuthGateway.Issuer/Microsoft.IdentityModel.JsonWebTokens-8.25.0` | `master` | `ef5cc270b2843f4c9629d9589b57a2dc10cd8dd0` | Open |
| [#54](https://github.com/marcosbrandi/Auth-Gateway/pull/54) | `dependabot/nuget/src/AuthGateway.Infrastructure/multi-2bc1b6e7e3` | `master` | `0fb93fcc4042b29679b55ec66de3fb768865f969` | Open |
| [#53](https://github.com/marcosbrandi/Auth-Gateway/pull/53) | `dependabot/nuget/src/AuthGateway.Infrastructure/Microsoft.Bcl.Cryptography-11.0.1` | `master` | `df7b3b530533cc968faa9fc9846661deb095d4b8` | Open |
| [#52](https://github.com/marcosbrandi/Auth-Gateway/pull/52) | `dependabot/nuget/src/AuthGateway.AppHost/Aspire.Hosting.PostgreSQL-17.0.2` | `master` | `f81f8f457b9f27f2f95f8fc3c74476b6fa810a92` | Open |
| [#51](https://github.com/marcosbrandi/Auth-Gateway/pull/51) | `dependabot/nuget/src/AuthGateway.AppHost/Aspire.Hosting.AppHost-17.0.2` | `master` | `1cf769a4be9e1f1a237d5e2858e3f85337da3081` | Open |
| [#50](https://github.com/marcosbrandi/Auth-Gateway/pull/50) | `test/provider-uri-policy-connect-boundary` | `master` | `e14b7c5a928464975ef264a2c07cfc7d2a06cc23` | Open |
| [#49](https://github.com/marcosbrandi/Auth-Gateway/pull/49) | `test/assert-oidc-sid-session-correlation` | `master` | `b381fcf10a1538107eed714c4a4bafe6f0ba7e40` | Open |
| [#45](https://github.com/marcosbrandi/Auth-Gateway/pull/45) | `docs/backchannel-logout-delivery-design` | `master` | `6d642ca9e02cfd2c59c4dc3cce35fa2aaa56d61d` | Open |
| [#44](https://github.com/marcosbrandi/Auth-Gateway/pull/44) | `docs/other-providers-future-requirement` | `master` | `94be08989959c8c3141768bd87e29735592e33ff` | Draft |
| [#42](https://github.com/marcosbrandi/Auth-Gateway/pull/42) | `docs/multi-category-provider-platform` | `master` | `647ea9328b5d7a448634582cfbb5cdf4732dfec3` | Draft |
| [#41](https://github.com/marcosbrandi/Auth-Gateway/pull/41) | `test/isolate-bff-ef-store-postgres-schema` | `master` | `29db4215f1b100d24cdaa59aeb8663099e3647e7` | Open |
| [#40](https://github.com/marcosbrandi/Auth-Gateway/pull/40) | `docs/bff-threat-model-code-reconciliation` | `master` | `c507dfd7dc67ac59a7c9c4361828b03b736ca374` | Open |
| [#39](https://github.com/marcosbrandi/Auth-Gateway/pull/39) | `docs/bff-threat-model-and-key-requirements` | `master` | `1b07d9b082f72a548da4126f085940a9dd408e5f` | Open |
| [#38](https://github.com/marcosbrandi/Auth-Gateway/pull/38) | `docs/reconcile-project-status-2026-12-16` | `master` | `c54cd32409b745ad442d97bf69455428a65bdd10` | Open |
| [#37](https://github.com/marcosbrandi/Auth-Gateway/pull/37) | `docs/security-review-pr32-merged-status` | `master` | `c77ec487b646e9d0221a07d8e11119ae7f6ed286` | Open |
| [#36](https://github.com/marcosbrandi/Auth-Gateway/pull/36) | `test/bff-container-coordinated-backup-restore` | `master` | `a0eaf89f20eec03fd868234c5d9b1ff9c739786c` | Open |
| [#35](https://github.com/marcosbrandi/Auth-Gateway/pull/35) | `test/bff-container-validation-harness` | `master` | `eee93907ee0ae2423ed7df69b1c8c931910a721b` | Draft |
| [#34](https://github.com/marcosbrandi/Auth-Gateway/pull/34) | `docs/record-pr33-merge-2026-12-16` | `master` | `83ed03865481ddeccaf3aed53f42f1153df34edf` | Open |
| [#30](https://github.com/marcosbrandi/Auth-Gateway/pull/30) | `ops/bff-postgresql-validation-plan-2026-12-15` | `master` | `a3419195026e9ac03e5dc0ac5bdba7f333ee46d1` | Open |
| [#29](https://github.com/marcosbrandi/Auth-Gateway/pull/29) | `docs/record-pr28-merge-2026-12-15` | `master` | `8a49dacb59e73b5ceb3d9aea2f5904ae153ec5ba` | Open |

n. Follow Repo-Governance v1.5.0 `docs/governance/BRANCH-LIFECYCLE.md`: exact target-commit post-merge validation, merged-PR/source identity, protected/retained exclusions and cleanup workflow evidence are required.
- Branch comparisons are commit-graph metadata, not proof that any branch's work is obsolete or safe to remove.

---


# Auth-Gateway — Remote Branch Inventory (2026-12-29)

**Historical detail:** the sections below preserve the pre-PR #84, 55-ref inventory capture. Use the current live snapshot above for current branch counts and dispositions.

## 1. Default and protected branches

| Branch | Exact HEAD | Protected | Treatment |
|---|---|---:|---|
| `master` | `00f3dfc9de9dd9d16ff81c7915a1270b32326ce1` | Yes | Canonical integration branch; never a cleanup target. |
| `poc/openiddict-dotnet11` | `3210693aee0ec605f98853a91955e4efb0f9eb9b` | Yes | Retained POC integration base; outside the master-only cleanup path. |

GitHub reported these two refs as protected. The other 53 current refs were reported unprotected; open PR branches and other retained refs must still be preserved regardless of their protection flag.

## 2. Open pull requests — retain as active

All 24 branches below belong to open PRs. They remain active and are not cleanup candidates merely because they are unprotected.

| PR | Branch | Target | Head SHA at inventory capture | State |
|---:|---|---|---|---|
| [#84](https://github.com/marcosbrandi/Auth-Gateway/pull/84) | `chore/cleanup-reviewed-branches-2026-12-29` | master | `754dde9325b3d808181c469e4e4776e6122d5651` | Open; owner-reviewed abandoned-branch cleanup automation |
| [#68](https://github.com/marcosbrandi/Auth-Gateway/pull/68) | `chore/record-batch-query-rule` | master | `287ee4a18de136ce732c3137994c53c4b7de25f4` | Open |
| [#59](https://github.com/marcosbrandi/Auth-Gateway/pull/59) | `test/issuer-openiddict-postgres-atomicity` | master | `d4e6e0a05e2ed5b453fd15acc4802d362db0103a` | Draft |
| [#56](https://github.com/marcosbrandi/Auth-Gateway/pull/56) | `docs/bcl-operational-recovery` | `docs/backchannel-logout-delivery-design` | `b1f127d2c6f5c9364df58430599d092cb856a896` | Draft; stacked on PR #45; no exact-head CI |
| [#55](https://github.com/marcosbrandi/Auth-Gateway/pull/55) | `dependabot/nuget/src/AuthGateway.Issuer/Microsoft.IdentityModel.JsonWebTokens-8.25.0` | master | `ef5cc270b2843f4c9629d9589b57a2dc10cd8dd0` | Open |
| [#54](https://github.com/marcosbrandi/Auth-Gateway/pull/54) | `dependabot/nuget/src/AuthGateway.Infrastructure/multi-2bc1b6e7e3` | master | `0fb93fcc4042b29679b55ec66de3fb768865f969` | Open |
| [#53](https://github.com/marcosbrandi/Auth-Gateway/pull/53) | `dependabot/nuget/src/AuthGateway.Infrastructure/Microsoft.Bcl.Cryptography-11.0.1` | master | `df7b3b530533cc968faa9fc9846661deb095d4b8` | Open |
| [#52](https://github.com/marcosbrandi/Auth-Gateway/pull/52) | `dependabot/nuget/src/AuthGateway.AppHost/Aspire.Hosting.PostgreSQL-17.0.2` | master | `f81f8f457b9f27f2f95f8fc3c74476b6fa810a92` | Open |
| [#51](https://github.com/marcosbrandi/Auth-Gateway/pull/51) | `dependabot/nuget/src/AuthGateway.AppHost/Aspire.Hosting.AppHost-17.0.2` | master | `1cf769a4be9e1f1a237d5e2858e3f85337da3081` | Open |
| [#50](https://github.com/marcosbrandi/Auth-Gateway/pull/50) | `test/provider-uri-policy-connect-boundary` | master | `e14b7c5a928464975ef264a2c07cfc7d2a06cc23` | Open |
| [#49](https://github.com/marcosbrandi/Auth-Gateway/pull/49) | `test/assert-oidc-sid-session-correlation` | master | `b381fcf10a1538107eed714c4a4bafe6f0ba7e40` | Open |
| [#45](https://github.com/marcosbrandi/Auth-Gateway/pull/45) | `docs/backchannel-logout-delivery-design` | master | `6d642ca9e02cfd2c59c4dc3cce35fa2aaa56d61d` | Open; latest head validation passed |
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

## 3. Merged PR source branch disposition

A merge does not itself authorize deletion. Repo-Governance requires a successful post-merge validation on the exact resulting target-branch SHA, verified PR/source identity, and all protection/retention checks.

### 3.1 Merged into master and automatically cleaned after exact-SHA validation

PRs #82 and #83 are the newly integrated master-target PRs whose source branches were removed in this inventory cycle.

| PR | Source branch | PR head SHA | Merge SHA | Post-merge validation | Cleanup evidence |
|---:|---|---|---|---|---|
| #82 | `docs/reconcile-pr81-master-2026-12-29` | `e97f2dab32d420b1070e2cff48944fcb444079d7` | `be9626e67257ea0f0e05c5e67c3816e836c5f590` | [Validate master #52529624869](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529624869) — success on exact merge SHA | [Cleanup #52529760029](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529760029) — success; live branch lookup confirms absent |
| #83 | `docs/record-pr82-post-merge-validation-2026-12-29` | `bc01e15d02f1803b4fe92cae10c02bd622f08ea7` | `00f3dfc9de9dd9d16ff81c7915a1270b32326ce1` | [Validate master #52533034742](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52533034742) — success on exact merge SHA | [Cleanup #52533160549](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52533160549) — success; live branch lookup confirms absent |

### 3.2 Merged into master — 18 remaining source refs lack exact-SHA validation

There are 18 current source refs for PRs merged into `master`. All 18 were checked against the Actions run history by their full merge SHA. PR #27 has one matching `Validate master` push run, but it was cancelled; the other 17 have no matching run. Therefore none of these 18 branches is currently eligible for cleanup.

| PR | Branch | Source head SHA | Merge SHA | Exact merge-SHA validation |
|---:|---|---|---|---|
| #27 | `docs/update-project-memory-2026-12-14` | `a5f2476c9db9affdee0dd5ffefc69b87819460fe` | `1c6e076ea7cc4e8721e355ac61cc9fd6bdf7471a` | Cancelled; run [#49577670228](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49577670228) |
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
| #3 | `docs/post-merge-reconciliation` | `e2234ab23c65433a4ae2bed8cf315cda03684d00` | `4a2897d60dba2a4d5a2408ae40c63340c4d8d60c` | No matching run |
| #2 | `docs/add-mit-license` | `7519fa554a6b9625c3fc3c73118ce957d4de8a1d` | `1d0af52d4a5ed2d749ce1b1c4df61780d6e9dd7c` | No matching run |
| #1 | `foundation/identity-architecture` | `08e2767747674db237d7608d1b41983396e24829` | `ca0b31d120c8b69ac82fd6bd1a2e7c1e79eecdf9` | No matching run |

### 3.3 Merged into the POC branch — outside master cleanup

These three source branches were merged into `poc/openiddict-dotnet11`, not `master`. The current cleanup workflow is master-only. The POC target is protected and all three source refs remain present.

| PR | Source branch | Source head SHA | Merge SHA | Target |
|---:|---|---|---|---|
| #17 | `fix/consumer-sample-ci` | `5ac700f653fb4bc1af223a29a266d39e6c7823c5` | `3210693aee0ec605f98853a91955e4efb0f9eb9b` | `poc/openiddict-dotnet11` |
| #16 | `poc/consumer-sample` | `3efa8ed3ce9f47ef8a978fd4fedbb894a3fac586` | `590e47f3522915a1c078d6ea854e2bb942d1d777` | `poc/openiddict-dotnet11` |
| #4 | `fix/poc-security-hardening` | `eb731880d5b31163e1dd6d582538a0946a472a14` | `5838d9b2d3bb4568eb6c692c65e1d795b1c332e7` | `poc/openiddict-dotnet11` |

## 4. Closed without merge — reviewed disposition

These branches belong to PRs closed without merging. They are outside the merged-branch cleanup workflow and require the separate reviewed-abandoned process. PRs #31 and #64 are allowlisted candidates in proposed PR #84; PR #58 remains explicitly retained.

| PR | Branch | Source head SHA | State |
|---:|---|---|---|
| #64 | `feat/issuer-token-session-association` | `d9625cffa6ebe3a5cbdfe0deb3683f3bade4c842` | Candidate: duplicate of merged PR #63; owner-authored closure note; proposed cleanup in PR #84 |
| #58 | `docs/roadmap-2026-12-19` | `2dd523618d8ac9097958d1fc2cdcc639fe157af3` | Explicitly retained by prior owner-authored decision; do not delete |
| #31 | `test/bff-postgresql-provider-validation-2026-12-15` | `3323d36c4b888ceff9d25f2cf0b69216b7e92a71` | Candidate: five tests ported into merged PR #32; exact merge-SHA validation passed; proposed cleanup in PR #84 |

## 5. No matching PR as source — reviewed disposition

These six refs have no matching source branch among the repository's open or closed PRs. The PR #63 pre-rebase backup is a cleanup candidate after PR #63's successful merge validation; all POC bases and standalone test references remain preserved.

| Branch | Exact HEAD | Inventory note |
|---|---|---|
| `backup/pr63-before-rebase-aeb19238` | `aeb19238d7b15e1040dce4ab653d4dfa599ebf29` | Candidate: pre-rebase safety backup for merged and exact-SHA-validated PR #63; proposed cleanup in PR #84. |
| `poc/openiddict-dotnet10` | `fa1a2ddefe979c9453bdb2b7ee101b95bbb4647a` | POC/reference branch; preserve pending explicit disposition. |
| `poc/openiddict-dotnet11` | `3210693aee0ec605f98853a91955e4efb0f9eb9b` | Protected POC integration base for PRs #4, #16 and #17; preserve. |
| `test/bff-container-certificate-rollover` | `2a1976491eb94851f2745ff1cdd050ad660593cc` | Standalone validation branch; preserve pending ownership/reference review. |
| `test/bff-container-crash-recovery` | `49c36a095178900f29601a7bf3ae2df629875bf2` | Standalone validation branch; preserve pending ownership/reference review. |
| `test/bff-container-refresh-concurrency` | `9680f0183767226f0da150eb6142a6d8aa2477d0` | Standalone validation branch; preserve pending ownership/reference review. |

## 6. Cleanup and governance conclusion

- The master cleanup workflow now follows the adopted Repo-Governance v1.5.0 lifecycle: required `validation_run_id` for manual dispatch, hourly bounded backfill, exact validation workflow/repository/default-branch/SHA checks, unique merged-PR association, protected/retained-branch exclusions, unchanged source-head verification, least-privilege permissions and serialized execution.
- PR #82 merged at `be9626e67257ea0f0e05c5e67c3816e836c5f590`. Exact PR-head validation [#52529298570](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529298570) passed; exact post-merge validation [#52529624869](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529624869) passed on the merge SHA. The cleanup workflow [#52529760029](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529760029) succeeded, and the source branch `docs/reconcile-pr81-master-2026-12-29` was confirmed absent by a subsequent live branch lookup.
- The PR #84-open inventory contains 55 refs: 1 default branch, 24 open-PR branches, 18 merged-to-master source refs without exact-SHA validation, 3 POC-target merged source refs, 3 closed-unmerged PR refs and 6 unmatched refs. The 18 remaining source branches for PRs merged into `master` are not eligible on the evidence inspected: PR #27's matching validation was cancelled and the other 17 have no matching successful exact-merge-SHA run. They remain preserved.
- The three POC-target branches remain outside the master cleanup path. PR #58 is explicitly retained. PR #31, PR #64 and the PR #63 pre-rebase backup are the only candidates allowlisted in proposed PR #84; they have not yet been deleted. The remaining unmatched POC/test refs remain preserved.
- PR #83's source branch was deleted by the successful automated merged-branch workflow [#52533160549](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52533160549); live branch lookup confirmed it absent.
- The proposed abandoned-branch workflow in PR #84 uses an exact-ref allowlist, source/replacement PR identity checks, exact replacement merge-SHA validation, no-open-PR verification, protection checks and unchanged branch-tip verification. It has not yet run.
- No branch was deleted manually. Work-branch deletion remains exclusively workflow-driven; branches outside an approved workflow and its exact eligibility checks are preserved.

## 7. Normative reference

Follow the adopted [Repo-Governance v1.5.0](https://github.com/marcosbrandi/Repo-Governance/tree/40defd73fb4fbb11e5aa0f53969fd5989dab745b), especially [Branch Lifecycle](https://github.com/marcosbrandi/Repo-Governance/blob/40defd73fb4fbb11e5aa0f53969fd5989dab745b/docs/governance/BRANCH-LIFECYCLE.md). A merge alone does not make a branch eligible for deletion; successful post-merge validation on the exact resulting target SHA is required.


### Closed PR reconciliation — 2026-12-30

A fresh GitHub API query returned 64 closed pull requests: 61 merged and 3 closed without merge.

| Closed without merge | Source branch | Current ref state | Treatment |
|---:|---|---|---|
| [#31](https://github.com/marcosbrandi/Auth-Gateway/pull/31) | `test/bff-postgresql-provider-validation-2026-12-15` | Absent from the live 35-ref listing | Previously removed by the reviewed abandoned-branch automation in PR #84; no manual deletion. |
| [#64](https://github.com/marcosbrandi/Auth-Gateway/pull/64) | `feat/issuer-token-session-association` | Absent from the live 35-ref listing | Previously removed by the reviewed abandoned-branch automation in PR #84; no manual deletion. |
| [#58](https://github.com/marcosbrandi/Auth-Gateway/pull/58) | `docs/roadmap-2026-12-19` | Present in the live listing | Preserve; closed-unmerged documentation work remains available for reference. |

The other 61 closed PRs report a merge commit. Their source refs are either absent after the adopted automated cleanup or are separately classified as POC/retained refs in the inventory above. A closed PR alone is not a deletion instruction.


## 8. Live inventory addendum — 2026-12-30 after PR #94

A subsequent GitHub API snapshot after opening dependency-remediation PR #94 returned **37 remote refs and 27 open PRs**. The previous complete classification remains the 35-ref/25-open-PR snapshot recorded above; this addendum records the only newly introduced ref in this work session:

| Branch | Exact HEAD | PR state/base | Disposition |
|---|---|---|---|
| `fix/yamldotnet-18.1.2-apphost-advisory` | `9d8caf990f93589d67fba140a8562b11cc6d6ce6` | PR #94 open/Draft, targeting `master` at `aead010f0797fc9750229ea8a6c3970a0564f342` | Retain while PR is open; no cleanup or deletion is authorized. |
| `fix/efcore-obsolete-api-and-test-nullability` | `53c3f9344f6ea45284d698fb6a2842ca7974085c` | PR #95 open/Draft, targeting `master` at `aead010f0797fc9750229ea8a6c3970a0564f342` | Retain while PR is open; exact-head validation in progress. |

The nine refs without an open PR are unchanged from the preceding snapshot. This is a time-bound count, not a fresh ahead/behind or protection audit of every ref. No branch was deleted or allowlisted by this addendum.


## 9. Live inventory after PR #94 and #95 automated cleanup — 2026-12-31

The current GitHub snapshot is **34 refs**: 1 default `master`, 24 branches associated with open PRs, and 9 refs without an open PR. All 24 open PRs have matching remote head branches. The nine unmatched refs and their ahead/behind counts are shown in the live table above, compared against exact master SHA `933777a1af401d76bc7cb84f0112df279f8f9870`. `master` and `poc/openiddict-dotnet11` are protected; the other 32 refs are reported unprotected. All nine unmatched refs remain preserved; no deletion is proposed.

- PR #94 merged at `6d3fa6cfa62e5fb0beace3256390a5c97d881b2f`; exact post-merge validation [#911](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877647304) passed; automated cleanup [#203](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877891976) succeeded and `fix/yamldotnet-18.1.2-apphost-advisory` was confirmed absent.
- PR #95 merged at `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`; exact post-merge validation [#912](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877995301) passed; automated cleanup [#204](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52878243929) succeeded and `fix/efcore-obsolete-api-and-test-nullability` was confirmed absent.
- No manual branch deletion occurred. No unmatched branch was added to a cleanup allowlist.


## 10. Live inventory after PR #93 integration and automated cleanup — 2026-12-31

The current GitHub snapshot is **34 refs**: 1 default `master`, 24 branches associated with open PRs, and 9 refs without an open PR. All 24 open PRs have matching remote head branches. The nine unmatched refs and their ahead/behind counts above were re-compared against exact master SHA `c03aac153f558a8de2b2642012f46985ea5eacd1`; all remain preserved. `master` and `poc/openiddict-dotnet11` are protected; the other 32 refs are reported unprotected.

- PR #93 merged at `933777a1af401d76bc7cb84f0112df279f8f9870`; exact post-merge validation [#914](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52878843540) passed; automated cleanup [#206](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52878905139) succeeded and `docs/consolidated-audit-alignment-plan` was confirmed absent.
- PR #94 merged at `6d3fa6cfa62e5fb0beace3256390a5c97d881b2f`; exact validation #911 and cleanup #203 succeeded; its source branch is absent.
- PR #95 merged at `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`; exact validation #912 and cleanup #204 succeeded; its source branch is absent.
- No manual branch deletion occurred. No unmatched branch was added to a cleanup allowlist.
