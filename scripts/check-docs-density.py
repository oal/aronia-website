#!/usr/bin/env python3
"""Advisory density check for Markdown docs in seed/docs/.

Usage:
  scripts/check-docs-density.py [paths...]
  scripts/check-docs-density.py --strict seed/docs/ref/query-api.md

Flags high-signal prose density outliers:
  - Single paragraph or list item longer than --max-block words (default 100)
  - Single table cell longer than --max-cell words (default 55)
  - Unbroken prose wall longer than --max-wall words (default 350) without a
    heading, table, code fence, or directive block (callout, adminShot, variant)

Skips AGENTS.md, CLAUDE.md, and generated pages (first line starts with
"Generated from "). Stdlib only. Exits 0 by default (advisory); pass --strict
to exit 1 when findings are reported.
"""

from __future__ import annotations

import argparse
import pathlib
import re
import sys
from dataclasses import dataclass

LIST_ITEM = re.compile(r"^\s*(?:[-*+]|\d+\.)\s+(.*)$")
MD_LINK = re.compile(r"\[([^\]]+)\]\([^)]+\)")
TABLE_SEP = re.compile(r"^\s*\|?(?:\s*:?-{3,}:?\s*\|)+\s*:?-{3,}:?\s*\|?\s*$")
SKIP_NAMES = {"AGENTS.md", "CLAUDE.md"}


@dataclass
class Finding:
    path: pathlib.Path
    line: int
    kind: str
    words: int
    threshold: int
    preview: str


def count_words(text: str) -> int:
    plain = MD_LINK.sub(r"\1", text)
    plain = plain.replace("`", "")
    return len(plain.split())


def make_preview(text: str, limit: int = 68) -> str:
    clean = " ".join(MD_LINK.sub(r"\1", text).split())
    if len(clean) <= limit:
        return clean
    return clean[: limit - 1].rstrip() + "…"


def split_table_row(line: str) -> list[str]:
    stripped = line.strip()
    if stripped.startswith("|"):
        stripped = stripped[1:]
    if stripped.endswith("|"):
        stripped = stripped[:-1]
    # Split on unescaped pipes
    return [cell.strip() for cell in re.split(r"(?<!\\)\|", stripped)]


def check_file(
    path: pathlib.Path, max_block: int, max_cell: int, max_wall: int
) -> list[Finding]:
    text = path.read_text(encoding="utf-8")
    lines = text.splitlines()
    if not lines or lines[0].startswith("Generated from "):
        return []

    findings: list[Finding] = []
    in_fence = False
    fence_marker = ""
    in_directive = False

    block_kind: str | None = None
    block_start = 0
    block_parts: list[str] = []

    wall_start = 0
    wall_words = 0

    def flush_block() -> None:
        nonlocal block_kind, block_start, block_parts, wall_start, wall_words
        if not block_parts or block_kind is None:
            block_kind = None
            block_parts = []
            return
        joined = " ".join(block_parts)
        words = count_words(joined)
        if words > max_block:
            findings.append(
                Finding(
                    path=path,
                    line=block_start,
                    kind=block_kind,
                    words=words,
                    threshold=max_block,
                    preview=make_preview(joined),
                )
            )
        if not in_directive:
            if wall_words == 0:
                wall_start = block_start
            wall_words += words
        block_kind = None
        block_parts = []

    def flush_wall() -> None:
        nonlocal wall_start, wall_words
        if wall_words > max_wall:
            findings.append(
                Finding(
                    path=path,
                    line=wall_start,
                    kind="prose wall",
                    words=wall_words,
                    threshold=max_wall,
                    preview=f"unbroken prose from line {wall_start} without heading, table, code, or callout",
                )
            )
        wall_start = 0
        wall_words = 0

    for lineno, raw in enumerate(lines, start=1):
        stripped = raw.strip()

        # Fenced code blocks (``` or ````)
        fence_match = re.match(r"^(`{3,}|~{3,})", stripped)
        if fence_match:
            marker = fence_match.group(1)
            if not in_fence:
                flush_block()
                flush_wall()
                in_fence = True
                fence_marker = marker[0] * len(marker)
                continue
            elif re.fullmatch(
                re.escape(fence_marker[0]) + r"{" + str(len(fence_marker)) + r",}",
                stripped,
            ):
                in_fence = False
                fence_marker = ""
                continue
        if in_fence:
            continue

        # Custom directives (:::callout, :::adminShot, :::variant, :::)
        if stripped.startswith(":::"):
            flush_block()
            flush_wall()
            if stripped == ":::":
                in_directive = False
            else:
                in_directive = True
            continue

        # Headings break both blocks and prose walls
        if re.match(r"^#{1,6}\s", stripped):
            flush_block()
            flush_wall()
            continue

        # Horizontal rules break walls
        if re.match(r"^(?:---+|\*\*\*+|___+)$", stripped):
            flush_block()
            flush_wall()
            continue

        # Blank line ends the current block
        if not stripped:
            flush_block()
            continue

        # Tables break prose walls and have their own cell check
        if stripped.startswith("|") and "|" in stripped[1:]:
            flush_block()
            flush_wall()
            if TABLE_SEP.match(stripped):
                continue
            for idx, cell in enumerate(split_table_row(stripped), start=1):
                words = count_words(cell)
                if words > max_cell:
                    findings.append(
                        Finding(
                            path=path,
                            line=lineno,
                            kind=f"table cell (col {idx})",
                            words=words,
                            threshold=max_cell,
                            preview=make_preview(cell),
                        )
                    )
            continue

        # Blockquotes
        if stripped.startswith(">"):
            content = stripped.lstrip(">").strip()
            if not content:
                flush_block()
                continue
            if block_kind != "blockquote":
                flush_block()
                block_kind = "blockquote"
                block_start = lineno
            block_parts.append(content)
            continue

        # List items
        list_match = LIST_ITEM.match(raw)
        if list_match:
            flush_block()
            block_kind = "list item"
            block_start = lineno
            block_parts = [list_match.group(1).strip()]
            continue

        # Continuation line of a list item or paragraph
        if block_kind is None:
            block_kind = "paragraph"
            block_start = lineno
        block_parts.append(stripped)

    flush_block()
    flush_wall()
    return findings


def collect_files(args_paths: list[str]) -> tuple[list[pathlib.Path], bool]:
    if not args_paths:
        root = pathlib.Path("seed/docs")
        if not root.exists():
            print("error: seed/docs not found (run from repo root or pass paths)", file=sys.stderr)
            return [], True
        return sorted(
            p for p in root.rglob("*.md") if p.name not in SKIP_NAMES
        ), False
    files: list[pathlib.Path] = []
    missing = False
    for raw in args_paths:
        p = pathlib.Path(raw)
        if p.is_dir():
            files.extend(
                sorted(f for f in p.rglob("*.md") if f.name not in SKIP_NAMES)
            )
        elif p.is_file():
            files.append(p)
        else:
            print(f"error: path not found: {raw}", file=sys.stderr)
            missing = True
    return files, missing


def main() -> int:
    parser = argparse.ArgumentParser(
        description="Advisory density check for Markdown docs in seed/docs/."
    )
    parser.add_argument(
        "paths",
        nargs="*",
        help="Markdown files or directories to check (default: seed/docs)",
    )
    parser.add_argument(
        "--max-block",
        type=int,
        default=100,
        help="Max words for a single paragraph or list item (default: 100)",
    )
    parser.add_argument(
        "--max-cell",
        type=int,
        default=55,
        help="Max words for a single table cell (default: 55)",
    )
    parser.add_argument(
        "--max-wall",
        type=int,
        default=350,
        help="Max unbroken prose words without a heading, table, code block, or directive (default: 350)",
    )
    parser.add_argument(
        "--strict",
        action="store_true",
        help="Exit with status 1 if any findings are reported",
    )
    args = parser.parse_args()

    files, missing = collect_files(args.paths)
    if missing:
        return 2
    all_findings: list[Finding] = []
    for path in files:
        all_findings.extend(
            check_file(path, args.max_block, args.max_cell, args.max_wall)
        )

    for f in all_findings:
        print(
            f"{f.path}:{f.line}: {f.kind} is {f.words} words (>{f.threshold}) — {f.preview}"
        )

    if all_findings:
        by_file = len({f.path for f in all_findings})
        print(
            f"\n{len(all_findings)} density warning(s) across {by_file} file(s) "
            f"(checked {len(files)} file(s))."
        )
        return 1 if args.strict else 0

    print(f"0 density warnings (checked {len(files)} file(s)).")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
