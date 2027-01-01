#!/usr/bin/env python3
"""Require a structured Sync-Impact declaration that matches the PR diff.

This closes both directions of drift: code without criterion/status impact,
and status promotion without code/test evidence. It does not replace full
human review or an owner decision.
"""
from __future__ import annotations

import argparse
import json
import os
import re
import subprocess
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from project_state import STATE_REL, load_state, root_from

CODE_PREFIXES = ("src/", "tests/", "samples/", "scripts/", ".github/workflows/")
CODE_FILES = {"global.json", "Directory.Build.props", "Directory.Packages.props",
              "AuthGateway.slnx", ".dockerignore"}
DECISION_PREFIXES = ("docs/decisions/", "docs/architecture/", "docs/governance/")
SURFACES = {"README.md", "PROJECT_MEMORY.md", "docs/project-status.md",
            "docs/project-roadmap.md", "docs/architecture/overview.md", "docs/README.md"}


def parse_list(value: str) -> list[str]:
    value = value.strip()
    if value.lower() in {"", "none", "[]"}:
        return []
    if value.startswith("[") and value.endswith("]"):
        value = value[1:-1]
    return [x.strip().strip("`'\"") for x in value.split(",") if x.strip()]


def parse_impact(body: str) -> dict | None:
    match = re.search(r"^Sync-Impact:[ \t]*(.*)$", body, re.MULTILINE)
    if not match:
        return None
    impact = {"criteria": [], "decisions": [], "documents": [], "evidence": [],
              "status_change": "", "state_change": "", "reason": "",
              "owner_approval": "", "none": match.group(1).strip().lower() == "none"}
    tail = body[match.end():]
    for line in tail.splitlines():
        if line.startswith("## ") and impact["reason"]:
            break
        field = re.match(r"^\s{0,4}([a-z-]+):\s*(.*)$", line)
        if not field:
            continue
        key, value = field.group(1), field.group(2).strip()
        if key in {"criteria", "decisions", "documents", "evidence"}:
            impact[key] = parse_list(value)
        elif key == "status-change":
            impact["status_change"] = value
        elif key == "state-change":
            impact["state_change"] = value
        elif key in {"reason", "Reason"}:
            impact["reason"] = value
        elif key == "owner-approval":
            impact["owner_approval"] = value
    reason = re.search(r"^Reason:\s*(.+)$", body, re.MULTILINE)
    if reason and not impact["reason"]:
        impact["reason"] = reason.group(1).strip()
    return impact


def changed_files(root: Path, base: str, head: str) -> list[str]:
    result = subprocess.run(
        ["git", "diff", "--name-only", f"{base}...{head}"],
        cwd=root, capture_output=True, text=True)
    if result.returncode:
        raise SystemExit(f"cannot diff {base}...{head}: {result.stderr.strip()}")
    return [x for x in result.stdout.splitlines() if x]


def state_at(root: Path, sha: str) -> dict | None:
    result = subprocess.run(
        ["git", "show", f"{sha}:{STATE_REL}"], cwd=root,
        capture_output=True, text=True)
    if result.returncode:
        return None
    return json.loads(result.stdout)


def is_code(path: str) -> bool:
    return (path.startswith(CODE_PREFIXES) or path in CODE_FILES
            or path.endswith((".cs", ".csproj", ".props", ".targets", ".slnx",
                              "packages.lock.json", "Dockerfile")))


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--root")
    parser.add_argument("--base")
    parser.add_argument("--head", default="HEAD")
    parser.add_argument("--pr-body-file")
    parser.add_argument("--changed-files-file")
    parser.add_argument("--base-state-file")
    args = parser.parse_args()
    root = root_from(args.root)
    body = ""
    if args.pr_body_file:
        body = Path(args.pr_body_file).read_text(encoding="utf-8")
    else:
        body = os.environ.get("PR_BODY", "")
    if args.changed_files_file:
        files = [x.strip() for x in Path(args.changed_files_file).read_text().splitlines() if x.strip()]
    elif args.base:
        files = changed_files(root, args.base, args.head)
    else:
        print("Sync-Impact check FAILED:\n- --base or --changed-files-file is required")
        return 1

    # Dependency-only lockfile updates have no criterion impact by themselves;
    # they still enter drift and full validation scope.
    if files and all(x.endswith("packages.lock.json") or x == ".github/dependabot.yml" for x in files):
        print("Sync-Impact OK: dependency lockfile-only change.")
        return 0

    impact = parse_impact(body)
    errors: list[str] = []
    if impact is None:
        print("Sync-Impact check FAILED:\n- PR body must contain a structured Sync-Impact block")
        return 1

    state = load_state(root)
    criterion_ids = {c["id"] for c in state["criteria"]}
    decision_ids = {d["id"] for d in state["decisions"]}
    for cid in impact["criteria"]:
        if cid not in criterion_ids:
            errors.append(f"unknown criterion in Sync-Impact: {cid}")
    for did in impact["decisions"]:
        if did not in decision_ids:
            errors.append(f"unknown decision in Sync-Impact: {did}")

    code = [x for x in files if is_code(x)]
    decision_docs = [x for x in files if x.startswith(DECISION_PREFIXES) or x == "AGENTS.md"]
    new_docs = []
    if args.base:
        for path in files:
            if path.endswith(".md"):
                exists = subprocess.run(
                    ["git", "cat-file", "-e", f"{args.base}:{path}"],
                    cwd=root, capture_output=True)
                if exists.returncode:
                    new_docs.append(path)
    state_changed = STATE_REL in files
    surfaces_changed = [x for x in files if x in SURFACES]

    if impact["none"]:
        if not impact["reason"]:
            errors.append("Sync-Impact: none requires a Reason")
        if code and not impact["reason"]:
            errors.append("code change cannot declare no synchronization impact without a reason")
    else:
        if code and not impact["criteria"]:
            errors.append(f"code/configuration change requires Sync-Impact criteria: {code}")
        if code and impact["criteria"] and not state_changed and not impact["reason"]:
            errors.append("code change with criteria but no canonical state change requires a Reason "
                          "explaining why status/evidence did not change")
        if decision_docs and not impact["decisions"] and not impact["reason"]:
            errors.append(f"decision/contract/governance change requires Sync-Impact decisions: {decision_docs}")
        if decision_docs and impact["decisions"] and not state_changed and not impact["reason"]:
            errors.append("decision change without canonical register change requires a Reason")
        if new_docs and not set(new_docs).issubset(set(impact["documents"])):
            errors.append(f"new Markdown documents must be listed in Sync-Impact documents: {new_docs}")
        if surfaces_changed and not state_changed and not impact["documents"] and not impact["reason"]:
            errors.append("current-state surface change without canonical change requires documents or Reason")

    base_state = None
    if args.base_state_file:
        base_state = json.loads(Path(args.base_state_file).read_text(encoding="utf-8"))
    elif args.base:
        base_state = state_at(root, args.base)
    if base_state:
        before = {c["id"]: c for c in base_state.get("criteria", [])}
        after = {c["id"]: c for c in state["criteria"]}
        if set(before) != set(after) and not impact["owner_approval"]:
            errors.append("denominator change requires owner-approval in Sync-Impact")
        rank = {"Pending": 0, "Partial": 1, "Completed": 2}
        for cid in sorted(set(before) & set(after)):
            old, new = before[cid], after[cid]
            if old["status"] != new["status"]:
                if cid not in impact["criteria"]:
                    errors.append(f"status change {cid} must be listed in Sync-Impact criteria")
                if cid not in impact["status_change"]:
                    errors.append(f"status change {cid} must be named in status-change")
                if rank[new["status"]] > rank[old["status"]]:
                    # A closeout PR may reconcile a promotion whose evidence
                    # was already integrated in the exact base commit. That
                    # exception is fail-closed: Sync-Impact must name the
                    # exact base SHA and every evidence path must resolve
                    # there. Otherwise the promotion needs code/test change
                    # in this PR itself.
                    integrated_at_base = bool(args.base) and \
                        f"integrated-at:{args.base}" in impact["evidence"]
                    refs_at_base = integrated_at_base and bool(new.get("evidence_refs")) and all(
                        subprocess.run(
                            ["git", "cat-file", "-e",
                             f"{args.base}:{(ref.get('value') if ref.get('kind') == 'path' else ref.get('path'))}"],
                            cwd=root, capture_output=True).returncode == 0
                        for ref in new.get("evidence_refs", []))
                    if not code and not refs_at_base:
                        errors.append(
                            f"status promotion {cid} requires integrated code/test change in this PR "
                            f"or evidence integrated-at:{args.base} with evidence paths resolving at the base")
                    if not new.get("evidence_refs"):
                        errors.append(f"status promotion {cid} requires evidence_refs")
                    if new["status"] == "Completed" and not impact["evidence"]:
                        errors.append(f"Completed promotion {cid} requires evidence in Sync-Impact")
            if old.get("evidence_summary") != new.get("evidence_summary") and cid not in impact["criteria"]:
                errors.append(f"evidence change {cid} must be listed in Sync-Impact criteria")
        before_decisions = {d["id"] for d in base_state.get("decisions", [])}
        added_decisions = {d["id"] for d in state["decisions"]} - before_decisions
        for did in sorted(added_decisions):
            if did not in impact["decisions"]:
                errors.append(f"new decision {did} must be listed in Sync-Impact decisions")

    if errors:
        print("Sync-Impact check FAILED:")
        for error in errors:
            print(f"- {error}")
        return 1
    print(f"Sync-Impact OK: {len(files)} changed files, criteria={impact['criteria']}, decisions={impact['decisions']}.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
