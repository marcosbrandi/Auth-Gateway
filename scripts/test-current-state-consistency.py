#!/usr/bin/env python3
"""Negative tests for the current-state guard and Sync-Impact check."""
from __future__ import annotations

import json
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CHECK = ROOT / "scripts/check-current-state-consistency.py"
IMPACT = ROOT / "scripts/check-pr-sync-impact.py"


def run(*args: str) -> subprocess.CompletedProcess:
    return subprocess.run([sys.executable, *args], capture_output=True, text=True)


def copy_repo(destination: Path) -> None:
    shutil.copytree(
        ROOT, destination,
        ignore=shutil.ignore_patterns(".git", "bin", "obj", "__pycache__"))


def mutate_json(root: Path, fn) -> None:
    path = root / "docs/state/project-state.json"
    state = json.loads(path.read_text(encoding="utf-8"))
    fn(state)
    path.write_text(json.dumps(state, indent=2) + "\n", encoding="utf-8")


def expect_failure(name: str, root: Path, needle: str) -> None:
    result = run(str(CHECK), "--root", str(root))
    output = result.stdout + result.stderr
    if result.returncode == 0 or needle not in output:
        raise AssertionError(f"{name}: expected failure containing {needle!r}, got:\n{output}")
    print(f"negative OK: {name}")


def main() -> int:
    positive = run(str(CHECK), "--root", str(ROOT))
    if positive.returncode:
        print(positive.stdout + positive.stderr)
        return positive.returncode
    print("positive OK: current repository")

    current_percent = re.search(
        r"Progress:\*\* [^*]+ = \*\*([0-9.]+%)\*\*",
        (ROOT / "README.md").read_text(encoding="utf-8")).group(1)
    mutations = [
        ("rendered percentage divergence",
         lambda r: (r / "README.md").write_text(
             (r / "README.md").read_text().replace(current_percent, "99.9%", 1)),
         "rendered block"),
        ("unresolved decision",
         lambda r: mutate_json(r, lambda s: s["decisions"][0].update(
             disposition_kind="unresolved", criteria=[])),
         "unresolved disposition"),
        ("Completed without evidence",
         lambda r: mutate_json(r, lambda s: next(
             c for c in s["criteria"] if c["status"] == "Completed").update(evidence_refs=[])),
         "Completed requires resolvable evidence"),
        ("Partial without gap",
         lambda r: mutate_json(r, lambda s: next(
             c for c in s["criteria"] if c["status"] == "Partial").update(gap=None)),
         "requires a named gap"),
        ("unclassified document",
         lambda r: (r / "docs/unclassified.md").write_text("# Unclassified\n"),
         "every Markdown document must be classified"),
        ("historical seal removed",
         lambda r: (r / "docs/audits/2026-12-31-decision-crosswalk.md").write_text(
             (r / "docs/audits/2026-12-31-decision-crosswalk.md").read_text()
             .replace("sealed-closed-snapshot", "historical")),
         "missing sealed-closed-snapshot seal"),
        ("stale baseline",
         lambda r: mutate_json(r, lambda s: s["snapshot"].update(
             documented_baseline_sha="0" * 40)),
         "rendered block"),
        ("memory current section removed",
         lambda r: (r / "PROJECT_MEMORY.md").write_text(
             (r / "PROJECT_MEMORY.md").read_text().replace("## Current state", "## State", 1)),
         "PROJECT_MEMORY current section"),
    ]
    with tempfile.TemporaryDirectory() as tmp:
        for index, (name, mutate, needle) in enumerate(mutations):
            root = Path(tmp) / str(index)
            copy_repo(root)
            mutate(root)
            expect_failure(name, root, needle)

        # Impact: code without criteria.
        body = Path(tmp) / "body.md"
        changed = Path(tmp) / "changed.txt"
        body.write_text("Sync-Impact:\n  criteria: []\n  decisions: []\n")
        changed.write_text("src/AuthGateway.Issuer/Program.cs\n")
        result = run(str(IMPACT), "--root", str(ROOT),
                     "--pr-body-file", str(body),
                     "--changed-files-file", str(changed))
        if result.returncode == 0 or "requires Sync-Impact criteria" not in result.stdout:
            raise AssertionError(f"impact code negative failed:\n{result.stdout}{result.stderr}")
        print("negative OK: code without Sync-Impact criteria")

        # Impact: status promotion without evidence declaration.
        state = json.loads((ROOT / "docs/state/project-state.json").read_text())
        base_state = json.loads(json.dumps(state))
        target = next(c for c in base_state["criteria"] if c["status"] == "Completed")
        target["status"] = "Partial"
        target["gap"] = "fixture gap"
        base_file = Path(tmp) / "base-state.json"
        base_file.write_text(json.dumps(base_state))
        body.write_text(
            "Sync-Impact:\n"
            f"  criteria: [{target['id']}]\n"
            "  decisions: []\n"
            f"  status-change: {target['id']} Partial -> Completed\n"
            "  evidence: []\n")
        result = run(str(IMPACT), "--root", str(ROOT),
                     "--pr-body-file", str(body),
                     "--changed-files-file", str(changed),
                     "--base-state-file", str(base_file))
        if result.returncode == 0 or "requires evidence in Sync-Impact" not in result.stdout:
            raise AssertionError(f"impact promotion negative failed:\n{result.stdout}{result.stderr}")
        print("negative OK: Completed promotion without evidence")

        # Impact: closeout promotion reconciling evidence already integrated
        # at the exact base passes only with integrated-at:<base-sha>.
        base_state = json.loads(json.dumps(state))
        closeout = next(c for c in base_state["criteria"] if c["id"] == "P0-03b")
        closeout["status"] = "Partial"
        closeout["gap"] = "fixture gap"
        base_file.write_text(json.dumps(base_state))
        changed.write_text("docs/state/project-state.json\n")
        head = subprocess.run(
            ["git", "rev-parse", "HEAD"], cwd=ROOT,
            capture_output=True, text=True, check=True).stdout.strip()
        for name, evidence, should_pass in [
            ("closeout promotion with wrong integrated-at SHA",
             "integrated-at:" + "0" * 40, False),
            ("closeout promotion integrated at exact base",
             f"integrated-at:{head}", True),
        ]:
            body.write_text(
                "Sync-Impact:\n"
                "  criteria: [P0-03b]\n"
                "  decisions: [DEC-144]\n"
                "  status-change: P0-03b Partial -> Completed\n"
                f"  evidence: [{evidence}]\n")
            result = run(str(IMPACT), "--root", str(ROOT),
                         "--base", head,
                         "--pr-body-file", str(body),
                         "--changed-files-file", str(changed),
                         "--base-state-file", str(base_file))
            if should_pass and result.returncode:
                raise AssertionError(f"{name}: expected pass:\n{result.stdout}{result.stderr}")
            if not should_pass and (result.returncode == 0
                                    or "integrated-at:" not in result.stdout):
                raise AssertionError(f"{name}: expected failure:\n{result.stdout}{result.stderr}")
            print(f"{'positive' if should_pass else 'negative'} OK: {name}")

    print("Current-state consistency negative tests OK.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
