#!/usr/bin/env python3
"""Fail closed when roadmap, memory, documentation and code evidence diverge."""
import argparse
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from project_state import load_state, progress, root_from, validate


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--root")
    parser.add_argument("--base-sha")
    args = parser.parse_args()
    root = root_from(args.root)
    errors = validate(root, base_sha=args.base_sha)
    if errors:
        print("Current-state consistency check FAILED:")
        for error in errors:
            print(f"- {error}")
        return 1
    state = load_state(root)
    total = progress(state)["total"]
    print(
        "Current-state consistency OK: "
        f"baseline {state['snapshot']['documented_baseline_sha']}, "
        f"{total['points']:g}/{total['total']} = {total['percent']:.1f}%, "
        f"{len(state['decisions'])} decisions, {len(state['documents'])} classified documents."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
