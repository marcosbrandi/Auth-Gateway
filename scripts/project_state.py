#!/usr/bin/env python3
"""Canonical current-state model, rendering and fail-closed validation.

The JSON register in docs/state/project-state.json is the synchronization
index. ADRs/contracts remain normative for decision content; code and tests
remain evidence for criterion status. Rendered Markdown blocks are derived
from the register and must never be edited by hand.
"""
from __future__ import annotations

import json
import os
import re
import subprocess
from collections import Counter
from pathlib import Path

STATE_REL = "docs/state/project-state.json"
SURFACES = {
    "README.md": ("summary", "snapshot", "inventory", "progress"),
    "docs/project-status.md": ("summary", "snapshot", "inventory", "progress", "reserved", "process"),
    "docs/project-roadmap.md": ("summary", "snapshot", "progress", "reserved", "process"),
    "PROJECT_MEMORY.md": ("summary", "snapshot", "inventory", "progress", "reserved", "process"),
    "docs/architecture/overview.md": ("summary", "snapshot", "progress"),
    "docs/README.md": ("summary", "progress"),
}
HISTORICAL_SEAL = (
    "> **sealed-closed-snapshot** — historical snapshot, superseded for "
    "current state by [Project Status]({status_link}). Do not use counts, "
    "baselines, inventories or status claims below as current state."
)


def root_from(value: str | None = None) -> Path:
    if value:
        return Path(value).resolve()
    env = os.environ.get("PROJECT_STATE_ROOT")
    if env:
        return Path(env).resolve()
    return Path(__file__).resolve().parents[1]


def load_state(root: Path) -> dict:
    return json.loads((root / STATE_REL).read_text(encoding="utf-8"))


def progress(state: dict) -> dict:
    phases = {}
    for phase in state["phases"]:
        rows = [c for c in state["criteria"] if c["phase"] == phase["id"]]
        counts = Counter(c["status"] for c in rows)
        total = len(rows)
        points = counts["Completed"] + 0.5 * counts["Partial"]
        phases[phase["id"]] = {
            "name": phase["name"],
            "Completed": counts["Completed"],
            "Partial": counts["Partial"],
            "Pending": counts["Pending"],
            "total": total,
            "points": points,
            "percent": round(points / total * 100, 1) if total else 0.0,
        }
    total_rows = state["criteria"]
    counts = Counter(c["status"] for c in total_rows)
    points = counts["Completed"] + 0.5 * counts["Partial"]
    return {
        "phases": phases,
        "total": {
            "Completed": counts["Completed"],
            "Partial": counts["Partial"],
            "Pending": counts["Pending"],
            "total": len(total_rows),
            "points": points,
            "percent": round(points / len(total_rows) * 100, 1) if total_rows else 0.0,
        },
    }


def fmt_points(value: float) -> str:
    return str(int(value)) if float(value).is_integer() else f"{value:.1f}"


def render_block(state: dict, name: str) -> str:
    p = progress(state)
    t = p["total"]
    snap = state["snapshot"]
    inv = snap["volatile_inventory_observation"]
    if name == "summary":
        return "\n".join([
            f"**Audit:** {state['audit']['state']}. **Current priority:** {state['current_priority']}.",
            f"**Next step:** {state['next_step']}",
            f"**Progress:** {fmt_points(t['points'])}/{t['total']} = **{t['percent']:.1f}%** "
            f"({t['Completed']} Completed / {t['Partial']} Partial / {t['Pending']} Pending; "
            "Completed = 1, Partial = 0.5, Pending = 0).",
            "**Canonical register:** `docs/state/project-state.json`. "
            "**Single current-state entry point:** `docs/project-status.md`.",
        ])
    if name == "snapshot":
        return "\n".join([
            f"**Snapshot date:** {snap['date']}.",
            f"**Documented baseline:** `master` at `{snap['documented_baseline_sha']}`.",
            f"Baseline semantics: {snap['baseline_semantics']}.",
            "The documented baseline must be a real ancestor of `HEAD`; in a pull request it must equal the base `master` tip.",
        ])
    if name == "inventory":
        issues = ", ".join(f"#{x}" for x in inv["open_issues"])
        return "\n".join([
            f"**Volatile inventory — dated observation ({inv['observed_at']}):** "
            f"{inv['remote_branches']} remote branches, {inv['open_pull_requests']} open pull requests, "
            f"{inv['branches_without_open_pull_request']} branches without an open pull request; open issues {issues}.",
            f"Volatile inventory semantics: {inv['semantics']}.",
        ])
    if name == "progress":
        lines = [
            "| Phase | Completed | Partial | Pending | Total | Progress |",
            "|---|---:|---:|---:|---:|---:|",
        ]
        for phase_id, row in p["phases"].items():
            lines.append(
                f"| {phase_id} — {row['name']} | {row['Completed']} | {row['Partial']} | "
                f"{row['Pending']} | {row['total']} | {row['percent']:.1f}% |"
            )
        lines.append(
            f"| **Total** | **{t['Completed']}** | **{t['Partial']}** | **{t['Pending']}** | "
            f"**{t['total']}** | **{t['percent']:.1f}%** |"
        )
        return "\n".join(lines)
    if name == "reserved":
        lines = ["Reserved owner contradictions — not decided by synchronization:"]
        lines.extend(
            f"- {x['id']}" + (f" (formerly {x['former_id']})" if x.get("former_id") else "")
            + f": {x['title']}."
            for x in state["contradictions"]
        )
        return "\n".join(lines)
    if name == "process":
        return "\n".join([
            "Synchronization process: `docs/governance/current-state-synchronization.md`.",
            "Every pull request declares a structured `Sync-Impact` block; code, decision, document and status changes fail closed when their synchronization impact is missing.",
            "Percentages and current-state tables are rendered from `docs/state/project-state.json`; do not edit rendered blocks by hand.",
        ])
    raise KeyError(name)


def marked_block(state: dict, name: str) -> str:
    return f"<!-- project-state:begin {name} -->\n{render_block(state, name)}\n<!-- project-state:end {name} -->"


def replace_block(text: str, state: dict, name: str) -> str:
    pattern = re.compile(
        rf"<!-- project-state:begin {re.escape(name)} -->.*?<!-- project-state:end {re.escape(name)} -->",
        re.DOTALL,
    )
    replacement = marked_block(state, name)
    if pattern.search(text):
        return pattern.sub(lambda _: replacement, text, count=1)
    return text.rstrip() + "\n\n" + replacement + "\n"


def render_surfaces(root: Path, state: dict | None = None) -> list[str]:
    state = state or load_state(root)
    changed = []
    for rel, blocks in SURFACES.items():
        path = root / rel
        text = path.read_text(encoding="utf-8")
        new = text
        for block in blocks:
            new = replace_block(new, state, block)
        if new != text:
            path.write_text(new, encoding="utf-8")
            changed.append(rel)
    return changed


def git(root: Path, *args: str) -> subprocess.CompletedProcess:
    return subprocess.run(["git", *args], cwd=root, capture_output=True, text=True)


def validate(root: Path, base_sha: str | None = None) -> list[str]:
    errors: list[str] = []

    def check(condition: bool, message: str) -> None:
        if not condition:
            errors.append(message)

    state_path = root / STATE_REL
    if not state_path.exists():
        return [f"missing canonical register: {STATE_REL}"]
    try:
        state = load_state(root)
    except Exception as exc:  # fail closed with the parse error
        return [f"canonical register is not valid JSON: {exc}"]

    check(state.get("schema_version") == 1, "schema_version must be 1")
    for key in ("snapshot", "audit", "current_priority", "next_step", "governance",
                "validation", "phases", "decisions", "criteria", "constraints",
                "parked", "contradictions", "documents"):
        check(key in state, f"canonical register missing {key}")

    phase_ids = [p.get("id") for p in state.get("phases", [])]
    check(phase_ids == [f"P{i}" for i in range(8)], f"phases must be P0-P7, found {phase_ids}")

    criteria = state.get("criteria", [])
    criterion_ids = [c.get("id") for c in criteria]
    check(len(criterion_ids) == len(set(criterion_ids)), "criterion IDs must be unique")
    check(len(criteria) == 190, f"approved denominator must contain 190 criteria, found {len(criteria)}")
    criterion_set = set(criterion_ids)
    for c in criteria:
        cid = c.get("id", "<missing>")
        check(c.get("phase") in phase_ids, f"{cid}: unknown phase {c.get('phase')}")
        check(bool(c.get("title")), f"{cid}: title is required")
        check(bool(c.get("origin")), f"{cid}: origin is required")
        check(c.get("status") in {"Completed", "Partial", "Pending"}, f"{cid}: invalid status {c.get('status')}")
        check(bool(c.get("evidence_summary")), f"{cid}: evidence_summary is required")
        if c.get("status") in {"Partial", "Pending"}:
            check(bool(c.get("gap")), f"{cid}: Partial/Pending requires a named gap")
        refs = c.get("evidence_refs", [])
        if c.get("status") == "Completed":
            check(bool(refs), f"{cid}: Completed requires resolvable evidence_refs")
        for ref in refs:
            kind, value = ref.get("kind"), ref.get("value")
            if kind == "path":
                check(bool(value) and (root / value).exists(), f"{cid}: evidence path does not exist: {value}")
            elif kind == "symbol":
                path = ref.get("path", "")
                target = root / path
                check(target.exists(), f"{cid}: evidence symbol path does not exist: {path}")
                if target.exists():
                    check(value in target.read_text(encoding="utf-8", errors="ignore"),
                          f"{cid}: evidence symbol {value} not found in {path}")
            else:
                check(False, f"{cid}: unknown evidence kind {kind}")

    decisions = state.get("decisions", [])
    decision_ids = [d.get("id") for d in decisions]
    check(len(decision_ids) == len(set(decision_ids)), "decision IDs must be unique")
    for d in decisions:
        did = d.get("id", "<missing>")
        check(bool(d.get("title")) and bool(d.get("source")), f"{did}: title/source required")
        kind = d.get("disposition_kind")
        check(kind in {"criterion", "constraint", "parked", "contradiction", "exclusion"},
              f"{did}: unresolved disposition_kind {kind}")
        refs = d.get("criteria", [])
        check(all(x in criterion_set for x in refs), f"{did}: unknown criterion reference in {refs}")
        if kind == "criterion":
            check(bool(refs), f"{did}: criterion disposition requires criterion references")
        check(bool(d.get("disposition")), f"{did}: disposition text is required")

    for group in ("constraints", "parked", "contradictions"):
        ids = [x.get("id") for x in state.get(group, [])]
        check(len(ids) == len(set(ids)), f"{group} IDs must be unique")
        for item in state.get(group, []):
            check(bool(item.get("title")), f"{item.get('id')}: title required")
            if group == "parked":
                check(bool(item.get("state")) and bool(item.get("gate")),
                      f"{item.get('id')}: parked item requires state and gate")
            if group == "contradictions":
                check(item.get("state") == "reserved-owner-decision",
                      f"{item.get('id')}: contradiction must remain reserved")
                check(all(x in criterion_set for x in item.get("criteria", [])),
                      f"{item.get('id')}: unknown criterion reference")

    documents = state.get("documents", [])
    doc_paths = [d.get("path") for d in documents]
    check(len(doc_paths) == len(set(doc_paths)), "document paths must be unique")
    markdown = sorted(
        str(p.relative_to(root)) for p in root.rglob("*.md")
        if ".git" not in p.parts
    )
    check(sorted(doc_paths) == markdown,
          f"every Markdown document must be classified; unclassified={sorted(set(markdown)-set(doc_paths))}, missing={sorted(set(doc_paths)-set(markdown))}")
    decision_set = set(decision_ids)
    for doc in documents:
        rel = doc.get("path", "")
        check(bool(doc.get("role")) and bool(doc.get("state")), f"{rel}: role/state required")
        check(all(x in criterion_set for x in doc.get("criteria", [])),
              f"{rel}: unknown criterion reference")
        check(all(x in decision_set for x in doc.get("decisions", [])),
              f"{rel}: unknown decision reference")
        path = root / rel
        if not path.exists():
            continue
        text = path.read_text(encoding="utf-8", errors="ignore")
        if doc.get("state") == "sealed-superseded":
            check(doc.get("superseded_by") == "docs/project-status.md",
                  f"{rel}: sealed snapshot must point to docs/project-status.md")
            check("sealed-closed-snapshot" in text, f"{rel}: missing sealed-closed-snapshot seal")
            check("project-status.md" in text, f"{rel}: seal must link project status")
        if doc.get("state") == "current":
            current_text = text.split("## Historical repository status", 1)[0] if rel == "PROJECT_MEMORY.md" else text
            for stale in state.get("stale_current_claims", []):
                check(stale not in current_text, f"{rel}: stale current claim remains: {stale!r}")

    # Rendered surfaces must exactly match the canonical register.
    for rel, blocks in SURFACES.items():
        path = root / rel
        check(path.exists(), f"missing current-state surface {rel}")
        if not path.exists():
            continue
        text = path.read_text(encoding="utf-8")
        for block in blocks:
            check(marked_block(state, block) in text,
                  f"{rel}: rendered block {block} diverges; run scripts/render-project-state.py")

    readme = (root / "README.md").read_text(encoding="utf-8") if (root / "README.md").exists() else ""
    first_docs_link = re.search(r"\]\((docs/[^)]+)\)", readme)
    check(bool(first_docs_link) and first_docs_link.group(1) == "docs/project-status.md",
          "README first docs link must be docs/project-status.md")

    memory = (root / "PROJECT_MEMORY.md").read_text(encoding="utf-8") if (root / "PROJECT_MEMORY.md").exists() else ""
    check("## Current state" in memory.split("## Historical repository status")[0],
          "PROJECT_MEMORY current section must precede historical status")
    check("## Historical repository status" in memory,
          "PROJECT_MEMORY must seal history behind Historical repository status")

    baseline = state.get("snapshot", {}).get("documented_baseline_sha", "")
    check(bool(re.fullmatch(r"[0-9a-f]{40}", baseline or "")),
          "documented baseline must be a full lowercase SHA")
    if (root / ".git").exists() and baseline:
        resolved = git(root, "rev-parse", "--verify", f"{baseline}^{{commit}}")
        check(resolved.returncode == 0, f"documented baseline does not resolve: {baseline}")
        if resolved.returncode == 0:
            ancestor = git(root, "merge-base", "--is-ancestor", baseline, "HEAD")
            check(ancestor.returncode == 0,
                  "documented baseline is not an ancestor of HEAD (stale/divergent/shallow)")
            expected_base = base_sha or os.environ.get("PR_BASE_SHA")
            if expected_base:
                check(baseline == expected_base,
                      f"documented baseline {baseline} must equal pull-request base tip {expected_base}; refresh it in this PR")

    template = root / ".github/pull_request_template.md"
    template_text = template.read_text(encoding="utf-8") if template.exists() else ""
    check("Sync-Impact:" in template_text, "pull request template must require Sync-Impact")
    agents = root / "AGENTS.md"
    agents_text = agents.read_text(encoding="utf-8") if agents.exists() else ""
    check("docs/state/project-state.json" in agents_text and "Sync-Impact" in agents_text,
          "AGENTS.md must name the canonical register and Sync-Impact rule")

    # Workflow wiring is part of the process. Until the web-route workflow
    # edits land, this check intentionally fails rather than claiming CI
    # enforcement that does not exist.
    validate_wf = root / ".github/workflows/validate-master.yml"
    validate_text = validate_wf.read_text(encoding="utf-8") if validate_wf.exists() else ""
    for needle, label in [
        ("pull_request:\n", "validate workflow pull_request trigger"),
        ("python3 scripts/check-current-state-consistency.py", "validate workflow consistency step"),
        ("python3 scripts/test-current-state-consistency.py", "validate workflow negative tests"),
        ("python3 scripts/check-pr-sync-impact.py", "validate workflow Sync-Impact step"),
        ("samples/*", "validate workflow sample scope"),
        ("scripts/*", "validate workflow script scope"),
        (".github/workflows/*", "validate workflow workflow scope"),
    ]:
        check(needle in validate_text, f"missing {label}")
    check("branches:\n      - master" not in validate_text.split("push:")[0],
          "validate workflow pull_request trigger must not be limited to master base")

    drift_wf = root / ".github/workflows/drift-report.yml"
    drift_text = drift_wf.read_text(encoding="utf-8") if drift_wf.exists() else ""
    for needle, label in [
        ("schedule:", "drift schedule"),
        ("consistency:", "drift consistency job"),
        ("python3 scripts/drift-report.py", "drift report step"),
        ("issues: write", "drift issue permission"),
    ]:
        check(needle in drift_text, f"missing {label}")

    return errors
