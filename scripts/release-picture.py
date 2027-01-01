#!/usr/bin/env python3
"""Copy a screenshot of the admin into the site, for a release's notes, and print its step for seed/plan.yaml.

Usage: scripts/release-picture.py <shot> <name> "<alt text>"
       scripts/release-picture.py forms rn-26-forms "The Forms section: four forms, each with its number of new submissions."

The screenshot is the one in the Aronia.Admin.Demo package of the Aronia version the site uses (Directory.Packages.props), so run
it after moving the site to the release. Put the printed step beside the other rn- pictures, and its id in the notes:
:::change{for=editors picture=<id> caption="…"}
Stdlib only.
"""
import hashlib
import json
import re
import sys
import uuid
from pathlib import Path

if len(sys.argv) != 4:
    sys.exit(__doc__)
shot, name, alt = sys.argv[1:]
root = Path(__file__).resolve().parent.parent
version = re.search(r"<AroniaVersion>([^<]+)<", (root / "Directory.Packages.props").read_text())[1]
shots = Path.home() / ".nuget/packages/aronia.admin.demo" / version / "staticwebassets/shots"
source = shots / f"{shot}-1600w.webp"
if not source.exists():
    names = sorted(p.name.removesuffix("-1600w.webp") for p in shots.glob("*-1600w.webp"))
    sys.exit(f"{version} has no screenshot '{shot}'. It has: {', '.join(names) or 'none (restore the packages first)'}")
data = source.read_bytes()
(root / f"seed/files/{name}.webp").write_bytes(data)
# The id `$asset` would give the same file, as the seed's other pictures have.
namespace = re.search(r"^namespace: (\S+)", (root / "seed/plan.yaml").read_text(), re.M)[1]
print(f"""  - create: image
    key: {name}
    id: {uuid.uuid5(uuid.UUID(namespace), "asset:" + hashlib.sha256(data).hexdigest())}
    fields:
      blob: {{ $blob: "@files/{name}.webp" }}
      alt: {json.dumps(alt, ensure_ascii=False)}""")
