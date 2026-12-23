#!/usr/bin/env python3
"""Copy the releases' measurements from the Aronia repository (docs/perf/releases/) into the site, for the performance page.

Usage: scripts/import-performance.py [path to the Aronia repo, default ../aronia]

Run it after a release, once its results are in that repository, and commit what it writes:
AroniaSite.Cms/Performance/releases.json, with each release's times (the middle one, in ms) and memory (in MB).
Stdlib only.
"""
import json
import re
import sys
from pathlib import Path

source = Path(sys.argv[1] if len(sys.argv) > 1 else "../aronia") / "docs/perf/releases"
target = Path(__file__).resolve().parent.parent / "AroniaSite.Cms/Performance/releases.json"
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


folders = sorted((f for f in source.iterdir() if f.is_dir()), key=lambda f: [int(n) for n in re.findall(r"\d+", f.name)])
releases = [{"version": f.name, "postgres": profile(f / "vps.json"), "sqlite": profile(f / "small.json")} for f in folders]
target.write_text("[\n" + ",\n".join(json.dumps(r, separators=(",", ":")) for r in releases) + "\n]\n")
print(f"Wrote {len(releases)} releases, up to {releases[-1]['version']}, to {target}")
