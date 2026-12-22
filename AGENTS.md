# Repository agent instructions

The canonical repository-wide working memory is `PROJECT_MEMORY.md`. It describes the project as a whole and must reflect the state of all relevant branches, not only `master` or the current branch.

## Mandatory cross-repository memory consultation

Auth-Gateway and RockPedia are coupled projects. Before **every task or continuation** in either repository, consult the latest repository-wide `PROJECT_MEMORY.md` in the other repository as well as the current repository's memory. Do not rely only on a prior conversation summary or an old copy.

- When working in **RockPedia**, read the latest Auth-Gateway `PROJECT_MEMORY.md` first, then RockPedia's. Verify live branch heads, relevant implementation branches, open PRs and exact-SHA CI evidence before making assumptions about identity, OIDC, client registration, BFF, sessions, refresh, cookies or logout.
- When working in **Auth-Gateway** on any consumer-facing contract or behavior, read the latest RockPedia `PROJECT_MEMORY.md` too; verify its current integration needs and implementation state.
- Treat each repository's memory as the authoritative evolving handoff for that repository, but verify material claims against live GitHub branches, files, PRs and CI. Distinguish proposed/design-only, implemented, tested, integrated and production-ready states.
- If a change affects a shared contract or integration decision, update the relevant memory and documentation in **both repositories**, on their owning development branches, with explicit branch targets and current SHAs. Do not merge or consolidate branches without authorization.
- At closeout, reconcile both memories with the cross-project impact, exact branch heads, CI evidence and remaining work. If the other repository's memory or live state cannot be consulted, stop short of making integration assumptions and report the blocker.

## Mandatory preflight

1. Confirm the repository and task-owning branch from live GitHub refs; never assume the default branch is the implementation branch.
2. Read `PROJECT_MEMORY.md`, the root `README.md`, `docs/project-status.md`, and the architecture/POC documents relevant to the task.
3. Fetch the current head SHA of the owning branch and inspect relevant open PRs, their base/head relationship, and CI runs for the exact SHA.
4. Inspect other branches when the task affects cross-branch architecture, shared contracts, integration, release status or project-wide decisions.
5. Treat GitHub remote refs/files as source of truth. Do not infer local checkout state.

## During work

- Every substantive implementation, architecture, test, CI, security or documentation change must update `PROJECT_MEMORY.md` on the branch where the work occurs, in the same commit where practical or immediately afterward.
- Keep one repository-level narrative: record all relevant branches, their exact heads, ownership, PR status, verified evidence, unresolved gates and next steps. Clearly distinguish branch-specific implementation from integrated/default-branch state.
- When multiple branches are active, preserve each branch's still-relevant work. Reconcile copies deliberately; do not replace the memory with a branch-local summary.
- Every GitHub write must explicitly specify its target branch and use the latest head/blob SHA. Do not force-push or write to the default branch by omission.
- Never describe a running, cancelled, skipped or failed workflow as passed. CI evidence applies only to the exact SHA tested.
- Never store secrets, tokens, private keys or personal data.
- Do not merge, deploy, publish packages, create production migrations, delete branches or accept Proposed ADRs without explicit user authorization.

## Mandatory closeout

1. Re-fetch the branch head after the last write.
2. Re-check the latest relevant CI run for that exact SHA.
3. Update `PROJECT_MEMORY.md` with the resulting state and cross-branch impact; update `docs/project-status.md` when the high-level project status changes.
4. Verify that branch names, SHAs, PR lineage, evidence and remaining gates are accurate.
5. Report what changed and what remains unverified. A task is not complete while required memory/status updates are stale.

## UI standard — shared across the ecosystem (owner, 2026-12-17)

All of the owner's projects follow the same MudBlazor UI pattern:

- MudBlazor is the component library for pages, layouts, navigation, forms, tables, dialogs and dashboard visualizations.
- The home page is a MudBlazor dashboard component — statistics with charts and stat cards, expandable and filterable, with drill-down — not a static landing page.
- The app bar shows the logged-in user icon/menu at the top-right (profile, settings, sign out). Before Auth-Gateway login lands, the Development-only admin-mode toggle occupies that role; afterwards the logged-in role decides what is editable.
- Same pages, routes and endpoints for Admin, regular user and Visitor — the only difference is what is editable or shown; never a separate admin area.
- All code and UI text in English, always and without exception; localization is a future stage.

- Technical reference for evaluating Blazor dashboard/component libraries: https://adminlte.io/blog/blazor-admin-dashboard-templates/ — evaluate and suggest libraries from it when dashboard work comes up. MudBlazor remains the ecosystem standard unless the owner decides otherwise. Candidates worth evaluating: Radzen (charts/data grid), ApexCharts-style charts, and TabBlazor shell/layout ideas. Premium templates are visual reference only; no adoption without an explicit owner decision.
- Visual template reference: https://mudblazorwithjwt.azurewebsites.net/personal/dashboard — dashboard shell (app bar with user avatar/menu top-right, left navigation drawer with sections, breadcrumb, stat cards/charts) and its login component (centered Sign In card) as template references.

## Mandatory roadmap tracking

`docs/project-roadmap.md` and its linked tracking issue are the canonical progress tracker. After every completed activity, update both before starting the next activity: activity status and percentage, phase and overall percentages, exact owning branch and SHA, PR/merge evidence, required CI on the exact SHA, validation level (design/implementation/test/runtime/production), next queue item and decision history. Open or Draft PR work is not integrated. Recalibrate estimates against explicit acceptance criteria. Do not override owner deferrals or perform merge, package publication, deployment or production migration without explicit authorization.

## Independent project governance

This repository owns its roadmap, priorities, architecture, acceptance and releases. Connected projects retain independent governance. Track dependencies as contracts and integration risks, not authority over another project's backlog. Verify partner delivery against evidence in the owning repository.

After each completed activity, update the detailed roadmap and tracking issue, and synchronize the compact phase/percentage summary and roadmap link in the master README via PR. Do not treat open PRs or unverified runtime work as completed.
