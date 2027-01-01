#!/usr/bin/env python3
"""Check that the docs pages in seed/plan.yaml can be found by subject and by tag, and that no text is left over.

Usage: scripts/check-docs-structure.py

seed/docs/AGENTS.md has the rules: a how-to guide, topic guide or reference page has a subject, a tag is on at least three
pages of at least two kinds, and every file in seed/docs/ is a page's text. Stdlib only. Exits 1 when a rule is broken.
"""

from __future__ import annotations

import pathlib
import re
import sys
from collections import defaultdict

ROOT = pathlib.Path(__file__).resolve().parent.parent
KINDS = ("how-to", "topics", "reference")
NOT_PAGES = {"AGENTS.md", "CLAUDE.md"}


def main() -> int:
    plan = (ROOT / "seed/plan.yaml").read_text(encoding="utf-8")
    steps = re.split(r"(?m)^  - (?=create: )", plan)[1:]
    pages: dict[str, dict[str, str]] = {}
    tags: set[str] = set()
    for step in steps:
        kind, _, rest = step.partition("\n")
        key = re.search(r"(?m)^    key: (\S+)", rest)
        if key is None:
            continue
        if kind == "create: docTag":
            tags.add(key[1])
        if kind != "create: docPage":
            continue
        parent = re.search(r"(?m)^    parent: \{ \$key: (\S+) \}", rest)
        subject = re.search(r"(?m)^      subject: (\S+)", rest)
        listed = re.search(r"(?m)^      tags: \[(.*)\]", rest)
        pages[key[1]] = {
            "parent": parent[1] if parent else "",
            "subject": subject[1] if subject else "",
            "tags": " ".join(re.findall(r"\$key: (\S+)", listed[1])) if listed else "",
        }

    def kind_of(key: str) -> str:
        while pages[key]["parent"] in pages:
            key = pages[key]["parent"]
        return key

    problems: list[str] = []
    used: dict[str, list[str]] = defaultdict(list)
    for key, page in pages.items():
        if page["parent"] in KINDS and not page["subject"]:
            problems.append(f"{key}: has no subject")
        for tag in page["tags"].split():
            used[tag].append(key)
    for tag in sorted(tags | used.keys()):
        kinds = {kind_of(key) for key in used[tag]}
        if len(used[tag]) < 3 or len(kinds) < 2:
            problems.append(f"{tag}: on {len(used[tag])} pages of {len(kinds)} kinds; a tag needs 3 pages of 2 kinds")
    for file in sorted((ROOT / "seed/docs").rglob("*.md")):
        name = file.relative_to(ROOT / "seed").as_posix()
        if file.name not in NOT_PAGES and f"@{name}" not in plan:
            problems.append(f"seed/{name}: no page has this text")
    for problem in problems:
        print(problem)
    print(f"{len(pages)} pages, {len(tags)} tags, {len(problems)} problems")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
