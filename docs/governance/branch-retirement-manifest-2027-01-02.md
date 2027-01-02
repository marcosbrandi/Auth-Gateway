# Branch retirement manifest — 2027-01-02

Owner-approved branch retention/disposition manifest (DEC-155), recorded against
master `11ed47981dc7d6282319d7bb3c17521c290f2e39`. Live inventory at approval:
38 remote branches, 2 open pull requests (#135 and #136, both Dependabot) and
2 open issues (#57 tracker, #43 Other Providers). This is a dated manifest,
not permanent live state; re-check live refs before any execution.

## Disposition summary

- **Keep (4):** `master`, the protected `poc/openiddict-dotnet11`, and the two
  Dependabot branches that head open PRs #135 and #136.
- **Retirement allowlist (34):** every other branch, listed below with its
  exact head SHA at approval, including the four historical evidence branches
  the owner explicitly included on 2027-01-02.

## Execution gates and closeout

This document is the reviewed allowlist of record. It is deliberately **not**
`.github/branch-cleanup-candidates.json`: that active registry is read from
`master` by `cleanup-reviewed-branches.yml`, which also runs on schedule and
after successful master validation, requires a replacement PR with exact-SHA
validation evidence for every candidate, and retains `poc/*` by policy. Copying
these 34 entries there would turn merging this manifest into a live deletion
attempt and would not fit the ancestor/historical candidates.

Retirement therefore stayed behind separate gates, in order:

1. A dry-run report re-verifying every allowlisted branch still exists at the
   exact head SHA below, is unprotected, and is not the head or base of any
   open pull request. Any moved, protected or referenced branch is preserved
   and reported, never deleted.
2. Owner review of that dry-run inventory.
3. A separate explicit owner approval for the live execution, naming the
   exact branches and head SHAs. Approval of this manifest is not that approval.
4. Execution only through a governed, versioned mechanism whose safeguards
   cover all 34 candidates (including the `poc/*` ancestors and the four
   historical branches), with per-branch outcomes logged.

## Execution closeout — 2027-01-02

All gates above were satisfied in order. PR #144 merged this manifest at
master `cda991fb63c4b13d39af8ad118e1e599d003ddee`. The read-only dry-run then
re-verified **34/34** candidates at the exact head SHAs below, none protected
and none the head or base of an open pull request. The owner reviewed that
inventory and separately authorized live execution of the 34.

Execution ran from a new Codespace created from `master` (branch and clean
status verified in the terminal) using a governed script whose every deletion
was guarded by `--force-with-lease` on the exact manifest head, so a moved
branch would have been refused and preserved, never forced:

- Confirmation dry-run: `live=0 deleted=0 would_delete=34 preserved=0 total=34`.
- Live execution: `live=1 deleted=34 would_delete=0 preserved=0 total=34`.
- Remaining remote branches, verified live afterwards — exactly the 4 kept
  branches: `master`, `poc/openiddict-dotnet11`,
  `dependabot/github_actions/actions/github-script-9` (PR #135) and
  `dependabot/nuget/src/AuthGateway.Issuer/Microsoft.IdentityModel.JsonWebTokens-8.26.0`
  (PR #136).
- The Codespace was stopped (not deleted) immediately after execution and
  confirmed stopped.

This manifest is now a sealed execution record. The allowlist below names
branches that no longer exist; do not re-execute it. Disposition of Dependabot
PRs #135 and #136 remains a separate pending decision.

## Keep (4)

| Branch | Exact head SHA | Basis |
|---|---|---|
| `master` | `11ed47981dc7d6282319d7bb3c17521c290f2e39` | Default branch, protected. |
| `poc/openiddict-dotnet11` | `3210693aee0ec605f98853a91955e4efb0f9eb9b` | Protected POC branch; retained. |
| `dependabot/github_actions/actions/github-script-9` | `621ee95711d387816babaca12b5602f491598fde` | Head of open PR #135; disposition pending. |
| `dependabot/nuget/src/AuthGateway.Issuer/Microsoft.IdentityModel.JsonWebTokens-8.26.0` | `09ce1acd97c105024f6b802d62b48b8285f84dd3` | Head of open PR #136; disposition pending. |

## Retirement allowlist (34)

### Closed superseded pull request branches (23)

Content absorbed by the replacement recorded at each closure; exact head preserved in the closure record.

| Branch | Exact head SHA | Basis |
|---|---|---|
| `docs/backchannel-logout-delivery-design` | `6d642ca9e02cfd2c59c4dc3cce35fa2aaa56d61d` | PR #45, superseded by PR #141 |
| `docs/bcl-operational-recovery` | `b1f127d2c6f5c9364df58430599d092cb856a896` | PR #56, superseded by PR #141 |
| `docs/multi-category-provider-platform` | `647ea9328b5d7a448634582cfbb5cdf4732dfec3` | PR #42, superseded by PR #141 |
| `docs/other-providers-future-requirement` | `94be08989959c8c3141768bd87e29735592e33ff` | PR #44, superseded by PR #141 |
| `docs/bff-threat-model-and-key-requirements` | `1b07d9b082f72a548da4126f085940a9dd408e5f` | PR #39, superseded by PR #141 |
| `docs/bff-threat-model-code-reconciliation` | `c507dfd7dc67ac59a7c9c4361828b03b736ca374` | PR #40, superseded by PR #141 |
| `docs/record-pr28-merge-2026-12-15` | `8a49dacb59e73b5ceb3d9aea2f5904ae153ec5ba` | PR #29, superseded; closed 2027-01-02 |
| `ops/bff-postgresql-validation-plan-2026-12-15` | `a3419195026e9ac03e5dc0ac5bdba7f333ee46d1` | PR #30, superseded; closed 2027-01-02 |
| `docs/record-pr33-merge-2026-12-16` | `83ed03865481ddeccaf3aed53f42f1153df34edf` | PR #34, superseded; closed 2027-01-02 |
| `docs/security-review-pr32-merged-status` | `c77ec487b646e9d0221a07d8e11119ae7f6ed286` | PR #37, correction absorbed by PR #140 |
| `docs/reconcile-project-status-2026-12-16` | `c54cd32409b745ad442d97bf69455428a65bdd10` | PR #38, superseded; closed 2027-01-02 |
| `test/assert-oidc-sid-session-correlation` | `b381fcf10a1538107eed714c4a4bafe6f0ba7e40` | PR #49, superseded by PR #133 |
| `test/provider-uri-policy-connect-boundary` | `e14b7c5a928464975ef264a2c07cfc7d2a06cc23` | PR #50, superseded by PR #134 |
| `test/isolate-bff-ef-store-postgres-schema` | `29db4215f1b100d24cdaa59aeb8663099e3647e7` | PR #41, superseded by PR #137 |
| `test/issuer-openiddict-postgres-atomicity` | `d4e6e0a05e2ed5b453fd15acc4802d362db0103a` | PR #59, superseded by PR #138 |
| `test/bff-container-coordinated-backup-restore` | `a0eaf89f20eec03fd868234c5d9b1ff9c739786c` | PR #36, superseded by PR #139 |
| `test/bff-container-validation-harness` | `eee93907ee0ae2423ed7df69b1c8c931910a721b` | PR #35, superseded by PR #139 |
| `chore/record-batch-query-rule` | `287ee4a18de136ce732c3137994c53c4b7de25f4` | PR #68, superseded by PR #142 (DEC-153) |
| `docs/maanfee-template-2026-12-31` | `7e9d17d1e49cf4f1b6cec9d6391bca04b0607892` | PR #112, superseded by PR #143 (DEC-154) |
| `audit/p5-resilience-ops-source-mapping-2026-12-31` | `3ff82147ab96cd3a33c912da2f050d9a2959fe20` | PR #110, superseded by PRs #116-#121 |
| `audit/p6-other-providers-source-mapping-2026-12-31-v2` | `8c57fcc9947b6887e2f7d3d143883e8a9a4e18c4` | PR #114, superseded by PRs #116-#121 |
| `audit/p7-release-adoption-source-mapping-2026-12-31` | `d6641fe9c0e13f3b68c09018b4b8c3d37e1306cb` | PR #115, superseded by PRs #116-#121 |
| `docs/consolidated-audit-alignment-plan-2026-12-29` | `3b24824d615989d5f46f7cbc8fb511ff3f590a4c` | PR #92, superseded; closed 2026-12-31 |

### Container validation ancestors (3)

Verified ancestors of the PR #36 branch; content absorbed through PR #139.

| Branch | Exact head SHA | Basis |
|---|---|---|
| `test/bff-container-certificate-rollover` | `2a1976491eb94851f2745ff1cdd050ad660593cc` | Ancestor of PR #36 branch |
| `test/bff-container-crash-recovery` | `49c36a095178900f29601a7bf3ae2df629875bf2` | Ancestor of PR #36 branch |
| `test/bff-container-refresh-concurrency` | `9680f0183767226f0da150eb6142a6d8aa2477d0` | Ancestor of PR #36 branch |

### POC ancestors (4)

Verified ancestors of the retained, protected `poc/openiddict-dotnet11`; content preserved there.

| Branch | Exact head SHA | Basis |
|---|---|---|
| `poc/consumer-sample` | `3efa8ed3ce9f47ef8a978fd4fedbb894a3fac586` | Ancestor of poc/openiddict-dotnet11 |
| `fix/consumer-sample-ci` | `5ac700f653fb4bc1af223a29a266d39e6c7823c5` | Ancestor of poc/openiddict-dotnet11 |
| `fix/poc-security-hardening` | `eb731880d5b31163e1dd6d582538a0946a472a14` | Ancestor of poc/openiddict-dotnet11 |
| `poc/openiddict-dotnet10` | `fa1a2ddefe979c9453bdb2b7ee101b95bbb4647a` | Ancestor of poc/openiddict-dotnet11 |

### Historical evidence branches (4)

Not heads of a closed pull request and not ancestors of a retained branch; included in the retirement allowlist by explicit owner decision 2027-01-02.

| Branch | Exact head SHA | Basis |
|---|---|---|
| `audit/p4-bff-source-mapping-2026-12-31` | `1b4047784ce1e212a9c7ce5e2a3008cb300b4d10` | Historical audit evidence |
| `audit/p6-other-providers-source-mapping-2026-12-31` | `d77265df0530f0892914251181c9e07ba2baae45` | Historical audit evidence (v1) |
| `docs/close-out-pr100-and-execution-plan-state-2026-12-31` | `3e55cec23979026f9efe2f8d4b064aa56ea3fe5b` | Historical close-out evidence |
| `docs/roadmap-2026-12-19` | `2dd523618d8ac9097958d1fc2cdcc639fe157af3` | Historical roadmap evidence |
