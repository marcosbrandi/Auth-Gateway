#!/usr/bin/env python3
"""Render current-state Markdown blocks from docs/state/project-state.json."""
import argparse
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from project_state import render_surfaces, root_from


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--root")
    args = parser.parse_args()
    changed = render_surfaces(root_from(args.root))
    print("Rendered current-state surfaces: " + (", ".join(changed) if changed else "already current"))
    return 0


if __name__ == "__main__":
    sys.exit(main())
