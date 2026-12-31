#!/usr/bin/env python3
"""Validate current-state agreement across README, roadmap and project status.

Dependency-free (Python standard library only). The dated snapshot is a
historical synchronization point, never a claim about the live master head.
When a new synchronization snapshot is recorded, update EXPECTED_SNAPSHOT and
all three documents in the same change.
"""

from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
DOCUMENTS = {
    "README.md": ROOT / "README.md",
    "docs/project-roadmap.md": ROOT / "docs/project-roadmap.md",
    "docs/project-status.md": ROOT / "docs/project-status.md",
}

EXPECTED_SNAPSHOT = (
    "**Dated synchronization snapshot (2026-12-31):** baseline "
    "`5954ac301ca8dc626bce34f3f0b9f161d98a1249` (PR #120); inventory: "
    "41 remote branches, 28 open PRs, 12 branches without an open PR. "
    "This is a dated snapshot, not a claim that the baseline is the current "
    "`master` head; verify live refs before relying on it."
)
EXPECTED_PHASES = {
    "P0": (7, 5, 1, 13, "73.1"),
    "P1": (17, 19, 1, 37, "71.6"),
    "P2": (5, 14, 10, 29, "41.4"),
    "P3": (12, 22, 13, 47, "48.9"),
    "P4": (12, 5, 3, 20, "72.5"),
    "P5": (0, 4, 16, 20, "10.0"),
    "P6": (0, 0, 13, 13, "0.0"),
    "P7": (0, 0, 11, 11, "0.0"),
}
EXPECTED_TOTAL = (53, 69, 68, 190, "46.1")
FORBIDDEN_CURRENT_CLAIMS = (
    "current synchronized baseline",
    "synchronized baseline `282fb6c",
    "42 remote branches",
    "13 branches have no open PR",
    "13 branches without an open PR",
)

ROW = re.compile(
    r"^\|\s*(?:\*\*)?(P[0-7]|Total)(?:\*\*)?(?:\s+—[^|]*)?\s*\|"
    r"\s*(?:\*\*)?(\d+)(?:\*\*)?\s*\|"
    r"\s*(?:\*\*)?(\d+)(?:\*\*)?\s*\|"
    r"\s*(?:\*\*)?(\d+)(?:\*\*)?\s*\|"
    r"\s*(?:\*\*)?(\d+)(?:\*\*)?\s*\|"
    r"\s*(?:\*\*)?(\d+\.\d)%(?:\*\*)?\s*\|",
    re.MULTILINE,
)


def percent(completed: int, partial: int, total: int) -> str:
    return f"{(completed + 0.5 * partial) / total * 100:.1f}"


def main() -> int:
    errors: list[str] = []
    parsed: dict[str, dict[str, tuple[int, int, int, int, str]]] = {}

    # The expected table itself must be arithmetically closed.
    sums = tuple(sum(row[i] for row in EXPECTED_PHASES.values()) for i in range(4))
    if sums != EXPECTED_TOTAL[:4]:
        errors.append(f"expected phase sums {sums} != expected total {EXPECTED_TOTAL[:4]}")
    for phase, (completed, partial, pending, total, shown) in EXPECTED_PHASES.items():
        if completed + partial + pending != total:
            errors.append(f"{phase}: statuses do not sum to {total}")
        if percent(completed, partial, total) != shown:
            errors.append(f"{phase}: expected percentage {shown} is not derived from statuses")
    if percent(*EXPECTED_TOTAL[:2], EXPECTED_TOTAL[3]) != EXPECTED_TOTAL[4]:
        errors.append("overall percentage is not derived from 53/69/190")

    # Inventory arithmetic: protected master + open-PR heads + unmatched branches.
    if 1 + 28 + 12 != 41:
        errors.append("snapshot inventory arithmetic is inconsistent")

    for name, path in DOCUMENTS.items():
        text = path.read_text(encoding="utf-8")
        if text.count(EXPECTED_SNAPSHOT) != 1:
            errors.append(f"{name}: dated snapshot line missing or duplicated")
        if "87.5/190 = **46.1%**" not in text:
            errors.append(f"{name}: overall 87.5/190 = 46.1% statement missing")
        if "190" not in text:
            errors.append(f"{name}: 190-criterion denominator missing")
        for forbidden in FORBIDDEN_CURRENT_CLAIMS:
            if forbidden in text:
                errors.append(f"{name}: stale current-state claim remains: {forbidden!r}")

        rows: dict[str, tuple[int, int, int, int, str]] = {}
        for match in ROW.finditer(text):
            key = match.group(1)
            value = (
                int(match.group(2)),
                int(match.group(3)),
                int(match.group(4)),
                int(match.group(5)),
                match.group(6),
            )
            if key in rows:
                errors.append(f"{name}: duplicate progress row {key}")
            rows[key] = value
        parsed[name] = rows

        expected_rows = dict(EXPECTED_PHASES)
        expected_rows["Total"] = EXPECTED_TOTAL
        if rows != expected_rows:
            errors.append(f"{name}: progress table diverges: {rows!r} != {expected_rows!r}")

    workflow = ROOT / ".github/workflows/validate-master.yml"
    workflow_text = workflow.read_text(encoding="utf-8") if workflow.exists() else ""
    required_step = (
        "      - name: Verify current-state consistency\n"
        "        shell: bash\n"
        "        run: python3 scripts/check-current-state-consistency.py\n"
    )
    if workflow_text.count(required_step) != 1:
        errors.append("validate-master.yml: consistency guard step missing or duplicated")

    document_names = list(parsed)
    for name in document_names[1:]:
        if parsed[name] != parsed[document_names[0]]:
            errors.append(f"{name}: progress table differs from {document_names[0]}")

    if errors:
        print("Current-state consistency check failed:")
        for error in errors:
            print(f"- {error}")
        return 1

    print(
        "Current-state consistency OK: dated 2026-12-31 snapshot, "
        "41/28/12 inventory, 190 criteria, 53/69/68, 46.1% overall."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
