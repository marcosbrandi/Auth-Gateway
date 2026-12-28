# Auth-Gateway — Project History

This document records significant completed milestones and one-off actions. Current state and future work belong in the [detailed roadmap](project-roadmap.md) and [project status](project-status.md).

## 2026-12-27 — ADR-006 implementation integrated and validated

- PR [#63](https://github.com/marcosbrandi/Auth-Gateway/pull/63) merged into `master` using a merge commit. Final PR head: `79de13bef6356fe232a5e0b6397e12e994111927`; 74 commits preserved.
- Merge commit: [`6356905643825dbff99f86ee20627ac1506be0d0`](https://github.com/marcosbrandi/Auth-Gateway/commit/6356905643825dbff99f86ee20627ac1506be0d0).
- Exact PR-head CI passed in [workflow #52193960490](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52193960490).
- Exact merge-SHA post-merge validation passed in [Validate master workflow #52196594283](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52196594283): relative Markdown links, product .NET build/tests and Issuer Docker image build.
- Automated source-branch cleanup passed in [workflow #52196795267](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52196795267); a subsequent branch lookup confirmed the branch was absent.
- Integrated behavior includes token-entry/session/grant associations, resource-scoped refresh-family rotation/replay, persisted session liveness on refresh, scoped logout, safe diagnostics and bounded association cleanup.
- The daily cleanup worker uses a 02:00 UTC default schedule, PostgreSQL advisory lock, 90-day token-creation-age cutoff and maximum 500 orphan associations per invocation. The separate 180-day refresh-history and 365-day security-audit purge jobs remain unimplemented.
- No production migration was executed, no deployment occurred and no package was published. Static review was not an independent security audit or production-readiness approval.
