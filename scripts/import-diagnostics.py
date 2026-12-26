#!/usr/bin/env python3
"""Copy the model and host diagnostics from the Aronia repository into the site, for the docs' code and name peeks.

Usage: scripts/import-diagnostics.py [path to the Aronia repo, default ../aronia]

Reads the analyzer descriptors for each code's title, default severity and message template, and the Diagnostics table in
seed/docs/ref/field-types.md for its meaning. Writes AroniaSite.Cms/Docs/diagnostics.json. Run it after Aronia's
diagnostics change and commit the file. Stdlib only.
"""
import json
import re
import sys
from pathlib import Path

repo = Path(sys.argv[1] if len(sys.argv) > 1 else "../aronia")
root = Path(__file__).resolve().parent.parent
target = root / "AroniaSite.Cms/Docs/diagnostics.json"
docs = root / "seed/docs/ref/field-types.md"
if not (repo / "src").is_dir():
    sys.exit(f"No Aronia sources at {repo / 'src'}")
if not docs.is_file():
    sys.exit(f"No diagnostics table at {docs}")
sources = [
    path for path in (repo / "src").rglob("*.cs")
    if path.is_file() and not any(part in ("obj", "bin") for part in path.parts)
]

DESCRIPTOR = re.compile(
    r'DiagnosticDescriptor\s+\w+\s*=\s*new\s*\(\s*'
    r'"(?P<code>ARN\d{4})"\s*,\s*"(?P<title>(?:[^"\\]|\\.)*)"\s*,\s*"(?P<message>(?:[^"\\]|\\.)*)"'
    r'[\s\S]*?DiagnosticSeverity\.(?P<severity>Error|Warning|Info)'
)


def unescape_csharp(text: str) -> str:
    escapes = {"n": "\n", "r": "\r", "t": "\t", '"': '"', "'": "'", "\\": "\\"}
    return re.sub(r"\\(.)", lambda match: escapes.get(match.group(1), match.group(0)), text)


def plain_markdown(text: str) -> str:
    text = re.sub(r"\[([^\]]+)\]\([^)]*\)", r"\1", text)
    text = text.replace("`", "").replace("\\|", "|")
    text = re.sub(r"\*\*|__", "", text).replace("*", "")
    return re.sub(r"\s+", " ", text).strip()


descriptors = {}
for path in sources:
    for match in DESCRIPTOR.finditer(path.read_text()):
        code = match.group("code")
        # ARN0010 has two descriptors for one id; keep the first title and prefer the first message's wording.
        if code not in descriptors:
            descriptors[code] = {
                "severity": match.group("severity"),
                "title": unescape_csharp(match.group("title")),
                "message": unescape_csharp(match.group("message")),
            }
        elif descriptors[code]["severity"] != match.group("severity"):
            # A code has one severity; keep the stricter error over a warning or info.
            order = {"Info": 0, "Warning": 1, "Error": 2}
            if order[match.group("severity")] > order[descriptors[code]["severity"]]:
                descriptors[code]["severity"] = match.group("severity")

meanings = {}
table_severities = {}
for line in docs.read_text().splitlines():
    if not line.startswith("| `ARN"):
        continue
    cells = [cell.strip().replace("\\|", "|") for cell in re.split(r"(?<!\\)\|", line.strip().strip("|"))]
    if len(cells) < 3:
        continue
    code = re.search(r"ARN\d{4}", cells[0])
    if not code:
        continue
    meanings[code.group(0)] = plain_markdown(cells[-1])
    if cells[1] in ("Error", "Warning", "Info"):
        table_severities[code.group(0)] = cells[1]

# The operation catalog's checks are in the field-types page as a sentence, not a table row.
fallbacks = {
    "ARN0101": "An [Operation] has no IOperationHandler implementation.",
    "ARN0102": "An operation type has more than one IOperationHandler implementation.",
    "ARN0103": "Two operations declare the same name.",
    "ARN0104": "A type has [Operation] but doesn't implement IOperation<TResult>.",
    "ARN0105": "The operation doesn't name its Effect and Scope on [Operation]. Use Scope = Scopes.None when whoever is signed in may run it.",
    "ARN0106": "The operation writes but names no permission, and its scope implies none. Add Permissions or implement IRequiresPermissions if it is meant for everyone.",
}

result = {}
for code in sorted(descriptors):
    entry = descriptors[code]
    meaning = meanings.get(code, fallbacks.get(code))
    if meaning is None:
        sys.exit(f"{code}: no meaning in {docs} or the fallbacks; add one to the script")
    if code in table_severities and table_severities[code] != entry["severity"]:
        sys.exit(f"{code}: the descriptor is {entry['severity']} but {docs} says {table_severities[code]}")
    result[code] = {
        "severity": entry["severity"],
        "title": entry["title"],
        "meaning": meaning,
        "message": entry["message"],
    }

target.parent.mkdir(parents=True, exist_ok=True)
target.write_text(json.dumps(result, indent=2, ensure_ascii=False) + "\n")
print(f"Wrote {len(result)} diagnostics to {target}")
