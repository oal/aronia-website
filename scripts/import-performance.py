#!/usr/bin/env python3
"""Copy the releases' measurements from the Aronia repository (docs/perf/releases/) into the site, for the performance page.

Usage: scripts/import-performance.py [path to the Aronia repo, default ../aronia]

Run it after a release, once its results are in that repository, and commit what it writes:
AroniaSite.Cms/Performance/releases.json, with each release's times (the middle one, in ms) and memory (in MB), and the
latest release's name in the page's text in seed/plan.yaml. That text is why the CDN, which keeps a page until its content
changes, drops the page when the seed is applied.
Stdlib only.
"""
import json
import re
import sys
from pathlib import Path

source = Path(sys.argv[1] if len(sys.argv) > 1 else "../aronia") / "docs/perf/releases"
root = Path(__file__).resolve().parent.parent
target = root / "AroniaSite.Cms/Performance/releases.json"
seed = root / "seed/plan.yaml"
if not source.is_dir():
    sys.exit(f"No measurements at {source}")


def profile(path: Path) -> dict | None:
    if not path.exists():
        return None
    run = json.loads(path.read_text())
    actions, memory = run["actions"], run["memory"]

    def most(key: str) -> int:
        return round(max(action.get(key) or 0 for action in actions.values()))

    def at(moment: str) -> list[int]:
        return [round(memory[moment]["hostMB"]), round(memory[moment].get("postgresMB") or 0)]

    return {
        "times": {name: round(action["p50"], 1) for name, action in actions.items()},
        "started": at("started, empty"),
        "busiest": [most("peakMB"), most("postgresPeakMB")],
        "after": at("after the work"),
    }


def order(folder: Path) -> tuple:
    """1.0.0-preview.2 before 1.0.0-preview.10 before 1.0.0-rc.1 before 1.0.0."""
    core, _, pre = folder.name.partition("-")
    parts = [(0, int(p), "") if p.isdigit() else (1, 0, p) for p in pre.split(".")] if pre else []
    return [int(n) for n in core.split(".")], not pre, parts


folders = sorted((f for f in source.iterdir() if f.is_dir()), key=order)
releases = [{"version": f.name, "postgres": profile(f / "vps.json"), "sqlite": profile(f / "small.json")} for f in folders]
target.write_text("[\n" + ",\n".join(json.dumps(r, separators=(",", ":")) for r in releases) + "\n]\n")
text, found = re.subn(r"(numbers from the first preview to )[^\s,]+", rf"\g<1>{releases[-1]['version']}", seed.read_text())
if found != 1:
    sys.exit(f"Wrote {target}, but found the latest release {found} times in {seed}, not once: name it there by hand")
seed.write_text(text)
print(f"Wrote {len(releases)} releases, up to {releases[-1]['version']}, to {target}")
