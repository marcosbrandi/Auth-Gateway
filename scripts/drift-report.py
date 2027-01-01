#!/usr/bin/env python3
"""Non-destructive live drift report for branches, PRs, issues and issue #57.

Schedule/manual runs publish one deduplicated comment on issue #57. The
workflow never deletes branches, closes PRs/issues or edits repository files.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import os
import sys
import urllib.request
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from project_state import load_state, marked_block, progress, root_from

MARKER = "<!-- auth-gateway-current-state-drift -->"


def issue_body(state: dict) -> str:
    payload = "\n\n".join(marked_block(state, x) for x in
                          ("summary", "snapshot", "inventory", "progress", "reserved", "process"))
    digest = hashlib.sha256(payload.encode()).hexdigest()
    return (
        "# Auth-Gateway — roadmap and progress tracking\n\n"
        f"<!-- project-state-sha256:{digest} -->\n\n"
        "This body is derived from `docs/state/project-state.json`. "
        "Live branch/PR/issue inventory is reported by the drift workflow; "
        "the dated observation below is not current state.\n\n"
        f"{payload}\n"
    )


def api(path: str, token: str, method: str = "GET", data: dict | None = None):
    request = urllib.request.Request(
        f"https://api.github.com{path}",
        method=method,
        data=json.dumps(data).encode() if data is not None else None,
        headers={
            "Accept": "application/vnd.github+json",
            "Authorization": f"Bearer {token}",
            "X-GitHub-Api-Version": "2022-11-28",
            "Content-Type": "application/json",
        },
    )
    with urllib.request.urlopen(request) as response:
        return json.loads(response.read() or b"null")


def paginate(path: str, token: str) -> list:
    items, page = [], 1
    separator = "&" if "?" in path else "?"
    while True:
        batch = api(f"{path}{separator}per_page=100&page={page}", token)
        items.extend(batch)
        if len(batch) < 100:
            return items
        page += 1


def build_report(state: dict, branches: list, prs: list, issues: list,
                 issue57_body: str) -> tuple[str, list[str]]:
    errors = []
    branch_names = {b["name"] for b in branches}
    pr_heads = {p["head"]["ref"] for p in prs}
    pr_bases = {p["base"]["ref"] for p in prs}
    without_pr = sorted(branch_names - pr_heads - {"master"})
    stacked = [p for p in prs if p["base"]["ref"] != "master"]
    missing_impact = [p["number"] for p in prs if "Sync-Impact:" not in (p.get("body") or "")]
    expected = issue_body(state)
    digest = expected.split("project-state-sha256:", 1)[1].split(" ", 1)[0].strip("- >")
    if f"project-state-sha256:{digest}" not in issue57_body:
        errors.append("issue #57 body diverges from canonical register; replace it with --render-issue-body output")
    inv = state["snapshot"]["volatile_inventory_observation"]
    total = progress(state)["total"]
    lines = [
        MARKER,
        "## Current-state drift report",
        "",
        f"Canonical progress: {total['points']:g}/{total['total']} = {total['percent']:.1f}%.",
        f"Documented baseline: `{state['snapshot']['documented_baseline_sha']}` "
        f"(dated snapshot {state['snapshot']['date']}, not the live master tip).",
        "",
        "### Live inventory",
        f"- Remote branches: {len(branches)} (dated observation: {inv['remote_branches']})",
        f"- Open pull requests: {len(prs)} (dated observation: {inv['open_pull_requests']})",
        f"- Branches without an open PR head: {len(without_pr)} "
        f"(dated observation: {inv['branches_without_open_pull_request']})",
        f"- Open issues: {len(issues)}",
        "",
        "### Open pull requests",
    ]
    lines.extend(
        f"- #{p['number']} {p['title']} (`{p['head']['ref']}` -> `{p['base']['ref']}`)"
        + (" [stacked]" if p in stacked else "")
        for p in sorted(prs, key=lambda x: x["number"])
    ) or lines.append("- (none)")
    lines.extend(["", "### Branches without an open PR head"])
    lines.extend(f"- `{name}`" for name in without_pr) or lines.append("- (none)")
    lines.extend(["", "### Drift findings"])
    if missing_impact:
        lines.append(f"- PRs without structured Sync-Impact: {missing_impact}")
    if stacked:
        lines.append(f"- Stacked PR bases requiring exact-head/base review: {[p['number'] for p in stacked]}")
    if errors:
        lines.extend(f"- {error}" for error in errors)
    if not missing_impact and not stacked and not errors:
        lines.append("- No structural drift findings. Inventory differences from the dated observation are expected and must be re-checked live.")
    lines.extend(["", "Non-destructive report: nothing was closed, deleted or edited in the repository."])
    return "\n".join(lines) + "\n", errors


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--root")
    parser.add_argument("--render-issue-body", action="store_true")
    parser.add_argument("--fixture-json")
    parser.add_argument("--write-comment", action="store_true")
    parser.add_argument("--fail-on-drift", action="store_true")
    args = parser.parse_args()
    root = root_from(args.root)
    state = load_state(root)
    if args.render_issue_body:
        print(issue_body(state), end="")
        return 0
    if args.fixture_json:
        fixture = json.loads(Path(args.fixture_json).read_text(encoding="utf-8"))
        report, errors = build_report(
            state, fixture["branches"], fixture["pull_requests"],
            fixture["issues"], fixture.get("issue57_body", ""))
        print(report, end="")
        return 1 if errors and args.fail_on_drift else 0

    token = os.environ.get("GITHUB_TOKEN", "")
    repo = os.environ.get("GITHUB_REPOSITORY", "marcosbrandi/Auth-Gateway")
    if not token:
        print("drift report requires GITHUB_TOKEN", file=sys.stderr)
        return 2
    branches = paginate(f"/repos/{repo}/branches", token)
    prs = paginate(f"/repos/{repo}/pulls?state=open", token)
    issues = [x for x in paginate(f"/repos/{repo}/issues?state=open", token)
              if "pull_request" not in x]
    issue57 = api(f"/repos/{repo}/issues/57", token)
    report, errors = build_report(state, branches, prs, issues, issue57.get("body") or "")
    print(report, end="")
    summary = os.environ.get("GITHUB_STEP_SUMMARY")
    if summary:
        Path(summary).write_text(report, encoding="utf-8")
    if args.write_comment:
        comments = paginate(f"/repos/{repo}/issues/57/comments", token)
        existing = next((c for c in comments if MARKER in (c.get("body") or "")), None)
        if existing:
            api(f"/repos/{repo}/issues/comments/{existing['id']}", token,
                method="PATCH", data={"body": report})
        else:
            api(f"/repos/{repo}/issues/57/comments", token,
                method="POST", data={"body": report})
    return 1 if errors and args.fail_on_drift else 0


if __name__ == "__main__":
    sys.exit(main())
