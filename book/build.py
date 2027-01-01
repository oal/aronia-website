#!/usr/bin/env -S uv run
# /// script
# requires-python = ">=3.11"
# dependencies = [
#   "typst==0.15.2",
#   "markdown-it-py==3.0.0",
#   "pyyaml==6.0.2",
#   "pillow==12.0.0",
# ]
# ///
"""Builds the Aronia book, a PDF of the website's docs: `uv run book/build.py`.

It reads seed/plan.yaml and the Markdown in seed/docs/, writes Typst into book/.build/, and compiles that with the design
in book/book.typ into book/dist/aronia-book.pdf. See book/README.md.
"""

from __future__ import annotations

import argparse
import datetime
import io
import json
import os
import re
import shutil
import subprocess
import sys
import time
import urllib.request
import uuid
import zipfile
from dataclasses import dataclass, field, replace
from pathlib import Path

import typst
import yaml
from markdown_it import MarkdownIt
from markdown_it.tree import SyntaxTreeNode
from PIL import Image

BOOK = Path(__file__).resolve().parent
REPO = BOOK.parent
SEED = REPO / "seed"
BUILD = BOOK / ".build"
SITE = "https://getaronia.com"

# The parts after the first, by the key of the page their chapters are under. The first part is the quickstart and the
# tutorial. Pages outside these parts (the comparisons) are not in the book, and links to them go to the website.
PARTS = ["topics", "how-to", "reference", "admin"]

# Text that is only true on the website, by file. The build stops when one no longer matches, so none goes stale.
REWRITES = {
    "editor-guide/index.md": [
        (
            "Hover over a pin to see what it marks, or expand any screenshot for a closer look.",
            "The numbers on a screenshot are those of the list under it.",
        ),
    ],
    "tutorial/index.md": [
        (
            "Where steps differ, use the tabs to pick your front end. Your choice carries across every page.",
            "Where steps differ, each version is marked with the front end it is for.",
        ),
    ],
}

FRONT_ENDS = {
    "tanstack": "TanStack Start",
    "astro": "Astro",
    "razor": "Razor",
    "headless": "TanStack Start and Astro",
}

# The width of the text in points, and the average width of a character in tables, for sharing out columns. Keep them the
# same as in book.typ.
MEASURE = 126 / 25.4 * 72
TABLE_TEXT, TABLE_CODE, TABLE_GUTTER = 4.15, 4.55, 11.0

# The subjects the website groups a part's chapters by, in its order (AroniaSite.Model/Docs.cs has the names too).
SUBJECTS = {
    "contentModel": "Content model",
    "changesetsAndPlans": "Changesets and plans",
    "frontEnds": "Front ends",
    "siteFeatures": "Site features",
    "apis": "APIs",
    "toolsAndAgents": "Tools and agents",
    "eventsAndJobs": "Events and jobs",
    "accessAndSecurity": "Access and security",
    "developAndTest": "Develop and test",
    "deployAndOperate": "Deploy and operate",
}

problems: list[str] = []


def warn(message: str) -> None:
    if message not in problems:
        problems.append(message)


# ---- The plan --------------------------------------------------------------------------------------------------------


@dataclass
class Page:
    key: str
    parent: str | None
    title: str
    summary: str = ""
    group: str = ""
    glance: str = ""
    body: str = ""
    file: str = ""
    slug: str = ""
    fields: dict = field(default_factory=dict)
    children: list["Page"] = field(default_factory=list)
    anchors: set[str] = field(default_factory=set)


def markdown_of(value: object) -> tuple[str, str]:
    """The text of a `$markdown` value, and the file it is in ("" when it is in the plan itself)."""
    text = value.get("$markdown", "") if isinstance(value, dict) else (value or "")
    if not text.startswith("@"):
        return text, ""
    name = text[1:].removeprefix("docs/")
    text = (SEED / value["$markdown"][1:]).read_text(encoding="utf-8")
    for old, new in REWRITES.get(name, []):
        if old not in text:
            sys.exit(f"seed/docs/{name} no longer says {old!r}: update REWRITES in book/build.py.")
        text = text.replace(old, new)
    return text, name


def read_pages() -> dict[str, Page]:
    plan = yaml.safe_load((SEED / "plan.yaml").read_text(encoding="utf-8"))
    pages: dict[str, Page] = {}
    for step in plan["steps"]:
        fields = step.get("fields") or {}
        if "create" not in step or "slug" not in fields:
            continue
        body, file = markdown_of(fields.get("body")) if step["create"] in ("docsIndex", "docPage") else ("", "")
        pages[step["key"]] = Page(
            key=step["key"],
            parent=(step.get("parent") or {}).get("$key"),
            title=fields.get("heading") or step["key"],
            summary=fields.get("summary") or fields.get("intro") or "",
            group=SUBJECTS[fields["subject"]] if fields.get("subject") else "",
            glance=markdown_of(fields.get("atAGlance"))[0],
            body=body,
            file=file,
            slug=fields["slug"] or "",
            fields=fields,
        )
    for page in pages.values():
        if page.parent in pages:
            pages[page.parent].children.append(page)
    return pages


def read_images() -> dict[str, tuple[Path, str]]:
    """The image assets in the plan, by id: the file a `blogImage` directive names and its alt text."""
    plan = yaml.safe_load((SEED / "plan.yaml").read_text(encoding="utf-8"))
    namespace = uuid.UUID(plan["namespace"])
    images: dict[str, tuple[Path, str]] = {}
    for step in plan["steps"]:
        fields = step.get("fields") or {}
        if step.get("create") != "image" or not isinstance(fields.get("blob"), dict):
            continue
        if not (file := fields["blob"].get("$blob")):
            continue
        if (given := step.get("id")) is not None:
            id = str(given)
        elif (key := step.get("key")) is not None:
            id = str(uuid.uuid5(namespace, key))
        else:
            continue
        images[id] = (SEED / file[1:], fields.get("alt") or "")
    return images


def by_group(pages: list[Page]) -> list[Page]:
    """The pages with each subject's together, in the subjects' order, as in the website's navigation."""
    order = ["", *SUBJECTS.values()]
    return sorted(pages, key=lambda page: order.index(page.group))


def url_of(page: Page, pages: dict[str, Page]) -> str:
    path = []
    while page.parent in pages:  # The front page has no parent, and its slug isn't in any address.
        path.insert(0, page.slug)
        page = pages[page.parent]
    return f"{SITE}/{'/'.join(path)}"


# ---- Typst text ------------------------------------------------------------------------------------------------------


def string(text: str) -> str:
    return json.dumps(text, ensure_ascii=False)


def prose(text: str) -> str:
    """Text as Typst markup. Quotes stay as they are, for Typst to make curly, but for the apostrophe in ".NET 10's", which it would
    take for the sign for feet."""
    text = re.sub(r"(?<=\d)'(?=[A-Za-z])", "\u2019", text)
    text = re.sub(r"([\\#$*_`<>@\[\]~=/+\-])", r"\\\1", text)
    return re.sub(r"^(\d+)([.)])", r"\1\\\2", text)


def pieces(code: str) -> list[str]:
    """Inline code, cut where a line may break. Only long runs without a space are cut, after punctuation or between the
    words of a name, and never so that fewer than three characters are left on a side. A line can't break before a quote."""
    out: list[str] = []
    for run in re.split(r"(?<= )", code):
        if len(run) <= 14:
            out.append(run)
            continue
        start = 0
        for match in re.finditer(r"(?<=[/.:,_=&?(){}\[\]|\-])(?=[A-Za-z0-9<$@])|(?<=[a-z0-9])(?=[A-Z])", run):
            if match.start() - start >= 3 and len(run.rstrip()) - match.start() >= 3:
                out.append(run[start : match.start()])
                start = match.start()
        out.append(run[start:])
    joined: list[str] = []
    for piece in out:  # A space already is a place to break, so only cuts inside a run need to be separate.
        if joined and joined[-1].endswith(" "):
            joined[-1] += piece
        elif piece:
            joined.append(piece)
    return joined


def inline_code(code: str) -> str:
    if re.fullmatch(r"(?:(?:Ctrl|Alt|Shift|Cmd|Option)\+)+\S+|[⌘⌥⇧⌃]+\S+", code):
        return f"#keys({string(code)});"
    return f"#c({', '.join(string(piece) for piece in pieces(code))});"


def slugify(text: str) -> str:
    """A heading's anchor as the website makes it: every run of other characters than letters and digits is one hyphen."""
    return re.sub(r"[\W_]+", "-", text.lower()).strip("-")


def label(key: str, anchor: str = "") -> str:
    return f"{key}--{re.sub(r'[^A-Za-z0-9_-]', '.', anchor)}" if anchor else key


# ---- Markdown to Typst -----------------------------------------------------------------------------------------------

markdown = MarkdownIt("commonmark", {"html": False}).enable(["table", "strikethrough"])
DIRECTIVE = re.compile(r"^:::(\w+)(?:\{(.*)\})?\s*$")
ATTRIBUTE = re.compile(r'(\w+)=(?:"((?:[^"\\]|\\.)*)"|([^\s}]+))')


def directives(text: str) -> list[tuple[str, dict[str, str], str]]:
    """The text as (name, attributes, text) blocks: "" for Markdown, else the name of the `:::` block."""
    blocks: list[tuple[str, dict[str, str], str]] = []
    name, attributes, lines, fence = "", {}, [], ""

    def close() -> None:
        if name or "".join(lines).strip():
            blocks.append((name, attributes, "\n".join(lines)))

    for line in text.split("\n"):
        mark = re.match(r"\s*(```+|~~~+)", line)
        if mark and not fence:
            fence = mark[1]
        elif mark and line.strip() == fence:
            fence = ""
        if not fence and not mark:
            if name and line.strip() == ":::":
                close()
                name, attributes, lines = "", {}, []
                continue
            if not name and (opening := DIRECTIVE.match(line)):
                close()
                name, lines = opening[1], []
                attributes = {k: q or p for k, q, p in ATTRIBUTE.findall(opening[2] or "")}
                continue
        lines.append(line)
    if name:
        warn(f"A :::{name} block is not closed")
    close()
    return blocks


def text_of(node: SyntaxTreeNode) -> str:
    if node.type in ("text", "code_inline"):
        return node.content
    if node.type in ("softbreak", "hardbreak"):
        return " "
    return "".join(text_of(child) for child in node.children)


class Converter:
    """Writes one page's Markdown as Typst. Run it over every page once before keeping what it writes, so that a link can
    find the headings of the pages after it."""

    def __init__(self, pages: dict[str, Page], included: set[str], shots: "Shots", images: dict[str, tuple[Path, str]]):
        self.pages, self.included, self.shots, self.images = pages, included, shots, images
        self.page: Page
        self.used: dict[str, int] = {}
        self.diagrams = 0

    def convert(self, page: Page, text: str) -> str:
        self.page, self.used = page, {}
        return self.blocks(text)

    def blocks(self, text: str) -> str:
        out: list[str] = []
        for name, attributes, body in directives(text):
            match name:
                case "":
                    out.append(self.markdown(body))
                case "callout":
                    tone = attributes.get("tone", "note")
                    out.append(f"#callout({string(tone)}, [{prose(attributes.get('title') or tone.title())}])[\n{self.markdown(body)}\n]")
                case "variant":
                    front_end = FRONT_ENDS[attributes.get("for", "tanstack")]
                    out.append(f"#variant([{front_end}])[\n{self.markdown(body)}\n]")
                case "adminShot":
                    out.append(self.shots.view(attributes["shot"], attributes.get("pins", ""), self.markdown(body)))
                case "blogImage":
                    out.append(self.image(attributes.get("picture", ""), attributes.get("caption", "")))
                case _:
                    warn(f"{self.page.key}: the book has no design for :::{name}, so only its text is shown")
                    out.append(self.markdown(body))
        return "\n\n".join(out)

    def markdown(self, text: str) -> str:
        return "\n\n".join(self.block(node) for node in SyntaxTreeNode(markdown.parse(text)).children)

    def children(self, node: SyntaxTreeNode) -> str:
        return "\n\n".join(self.block(child) for child in node.children)

    def block(self, node: SyntaxTreeNode) -> str:
        match node.type:
            case "paragraph":
                return self.children(node)
            case "inline":
                return self.inline(node)
            case "heading":
                return self.heading(node)
            case "bullet_list" | "ordered_list":
                tight = all(child.hidden for item in node.children for child in item.children if child.type == "paragraph")
                items = "".join(f"[{self.children(item)}]" for item in node.children)
                start = f", start: {node.attrs['start']}" if node.attrs.get("start") else ""
                return f"#{'list' if node.type == 'bullet_list' else 'enum'}(tight: {str(tight).lower()}{start}){items}"
            case "fence" | "code_block":
                return self.code(node.content.rstrip("\n"), node.info.split()[0] if node.info.strip() else "text")
            case "blockquote":
                return f"#quote(block: true)[{self.children(node)}]"
            case "table":
                return self.table(node)
            case "hr":
                return "#divider"
            case _:
                warn(f"{self.page.key}: the book leaves out a {node.type}")
                return ""

    def heading(self, node: SyntaxTreeNode) -> str:
        slug = slugify(text_of(node))
        count = self.used.get(slug, 0)
        self.used[slug] = count + 1
        slug = f"{slug}-{count + 1}" if count else slug  # As on the website: the second is -2.
        self.page.anchors.add(slug)
        # A part is level 1 and a chapter level 2; in a page's text the first level is ##.
        level = max(int(node.tag[1]), 2) + 1
        return f"#heading(level: {level})[{self.children(node)}]<{label(self.page.key, slug)}>"

    def inline(self, node: SyntaxTreeNode) -> str:
        out = ""
        for child in node.children:
            # A line may not break before a period, even after a space, so code such as `.Take(n)` needs a cut.
            if child.type == "code_inline" and out.endswith(" ") and child.content.startswith("."):
                out += "#cut;"
            out += self.span(child)
        return out

    def span(self, node: SyntaxTreeNode) -> str:
        """A run of text. A call ends with a semicolon, or Typst would take one in the text after it as its end."""
        match node.type:
            case "text":
                return prose(node.content)
            case "code_inline":
                return inline_code(node.content)
            case "softbreak":
                return " "
            case "hardbreak":
                return " \\\n"
            case "strong":
                return f"#strong[{self.inline(node)}];"
            case "em":
                return f"#emph[{self.inline(node)}];"
            case "s":
                return f"#strike[{self.inline(node)}];"
            case "link":
                return self.link(str(node.attrs.get("href", "")), self.inline(node))
            case _:
                warn(f"{self.page.key}: the book leaves out an inline {node.type}")
                return ""

    def link(self, href: str, body: str) -> str:
        key, anchor = self.page.key, ""
        if match := re.fullmatch(r"aronia:(?:\$|%24)([\w-]+)(?:\?[^#]*)?(?:#(.*))?", href):
            key, anchor = match[1], match[2] or ""
        elif href.startswith("#"):
            anchor = href[1:]
        else:
            return f"#link({string(SITE + href if href.startswith('/') else href)})[{body}];"
        page = self.pages.get(key)
        if page is None:
            warn(f"{self.page.key}: a link to {key}, which is not a docs page")
            return body
        if key not in self.included:
            return f"#link({string(url_of(page, self.pages) + (f'#{anchor}' if anchor else ''))})[{body}];"
        if anchor and anchor not in page.anchors:
            warn(f"{self.page.key}: a link to {key}#{anchor}, which has no such heading")
            anchor = ""
        return f"#link(<{label(key, anchor)}>)[{body}];"

    def image(self, target: str, caption: str) -> str:
        if target not in self.images:
            warn(f"{self.page.key}: the book has no picture for asset {target}")
            return self.markdown(caption)
        source, alt = self.images[target]
        path = picture(source, f"doc-{source.stem}", 1600)
        return f"#shot({string(path)}, alt: {string(alt)}, pins: ())[{prose(caption)}]"

    def code(self, text: str, language: str) -> str:
        if language == "mermaid":
            self.diagrams += 1
            described = re.search(r"^\s*accDescr:\s*(.+)$", text, re.M)
            if not described:
                warn(f"{self.page.key}: a diagram has no accDescr")
            return f"#diagram({string(text)}, alt: {string(described[1] if described else '')})"
        parts = "".join(f"({string(lang)}, {string(part)}), " for lang, part in segments(text, language))
        return f"#code({parts.rstrip()})"

    def table(self, node: SyntaxTreeNode) -> str:
        rows = [row.children for section in node.children for row in section.children]
        widths = column_widths(rows)
        header, *body = [["[" + self.inline_of(cell) + "]" for cell in row] for row in rows]
        columns = ", ".join(f"{width:.1f}pt" for width in widths)
        cells = "\n".join("  " + ", ".join(row) + "," for row in body)
        return f"#data(({columns},), ({', '.join(header)},),\n{cells}\n)"

    def inline_of(self, cell: SyntaxTreeNode) -> str:
        return "".join(self.block(child) for child in cell.children)


# The languages Typst can color. Razor and Astro files mix two of them.
LANGUAGES = {"sh": "sh", "shell": "sh", "bash": "sh", "csharp": "cs", "cs": "cs", "ts": "ts", "tsx": "tsx", "js": "js",
             "json": "json", "yaml": "yaml", "xml": "xml", "html": "html", "sql": "sql", "graphql": "graphql",
             "dockerfile": "dockerfile", "md": "md", "markdown": "md", "diff": "diff"}


def segments(text: str, language: str) -> list[tuple[str, str]]:
    """A code block as runs of lines in one language each."""
    if language == "astro":
        if match := re.match(r"---\n(.*?)\n---(?:\n|$)(.*)", text, re.S):
            return [("text", "---"), ("ts", match[1]), ("text", "---")] + ([("tsx", match[2])] if match[2] else [])
        return [("tsx", text)]
    if language == "razor":
        out: list[tuple[str, str]] = []
        inside = False
        for line in text.split("\n"):
            inside = inside or bool(re.match(r"@code\b", line))
            kind = "cs" if inside or re.match(r"@(using|inherits|inject|attribute|implements)\b", line) else "html"
            if out and out[-1][0] == kind:
                out[-1] = (kind, f"{out[-1][1]}\n{line}")
            else:
                out.append((kind, line))
            inside = inside and line != "}"
        return out
    return [(LANGUAGES.get(language, "text"), text)]


def column_widths(rows: list[list[SyntaxTreeNode]]) -> list[float]:
    """Shares the measure between a table's columns so that the table is about as short as it can be: every column gets its
    longest word, then the rest goes where it saves the most lines."""
    count = len(rows[0])
    natural, least = [0.0] * count, [20.0] * count
    sizes: list[list[float]] = []

    def leaves(node: SyntaxTreeNode) -> list[SyntaxTreeNode]:
        return [node] if not node.children else [leaf for child in node.children for leaf in leaves(child)]

    for row in rows:
        size = [0.0] * count
        for column, cell in enumerate(row[:count]):
            for leaf in leaves(cell):
                if leaf.type == "code_inline":
                    width = TABLE_CODE
                    words = [word for piece in pieces(leaf.content) for word in piece.split(" ")]
                else:
                    width = TABLE_TEXT
                    words = [word[:13] for word in leaf.content.split()]
                size[column] += len(leaf.content) * width
                least[column] = max([least[column], *(len(word) * width + 3 for word in words)])
            natural[column] = max(natural[column], size[column] + 6)
        sizes.append(size)
    available = MEASURE - TABLE_GUTTER * (count - 1)
    least = [min(a, b) for a, b in zip(least, natural)]
    if sum(least) >= available:
        return [width * available / sum(least) for width in least]
    widths = list(least)
    for i in sorted(range(count), key=natural.__getitem__):  # A short column is as wide as its text, if the others have room.
        others = sum(max(widths[j], .3 * available) for j in range(count) if j != i and widths[j] < natural[j])
        fixed = sum(widths[j] for j in range(count) if j != i and widths[j] >= natural[j])
        if natural[i] <= .32 * available and natural[i] + others + fixed <= available:
            widths[i] = natural[i]
    step = 4.0
    while available - sum(widths) >= step:
        saved = [0.0] * count
        for size in sizes:
            lines = [size[i] / widths[i] for i in range(count)]
            tallest = max(range(count), key=lines.__getitem__)
            if lines[tallest] > 1:
                saved[tallest] += lines[tallest] - size[tallest] / (widths[tallest] + step)
        growing = [i for i in range(count) if widths[i] < natural[i]]
        if not growing:
            break
        widths[max(growing, key=lambda i: (saved[i], natural[i] - widths[i]))] += step
    widths[-1] += available - sum(widths)
    return widths


# ---- Pictures --------------------------------------------------------------------------------------------------------


def picture(source: Path | io.BytesIO, name: str, width: int) -> str:
    """A picture as a JPEG in the build folder (Typst would store a WebP uncompressed), and its path for book.typ."""
    target = BUILD / "pictures" / f"{name}.jpg"
    target.parent.mkdir(parents=True, exist_ok=True)
    image = Image.open(source).convert("RGB")
    if image.width > width:
        image = image.resize((width, round(image.height * width / image.width)), Image.Resampling.LANCZOS)
    image.save(target, quality=88, subsampling=0, optimize=True)
    return f".build/pictures/{name}.jpg"


class Shots:
    """The admin screenshots of the Aronia.Admin.Demo package at the site's version: from the NuGet cache when the site has
    been built on this machine, else downloaded from nuget.org into the build folder."""

    ID = "aronia.admin.demo"

    def __init__(self, version: str):
        self.folder = Path(os.environ.get("NUGET_PACKAGES", Path.home() / ".nuget/packages")) / self.ID / version / "staticwebassets"
        if not (self.folder / "shots/shots.json").exists():
            self.folder = BUILD / "admin-demo" / version / "staticwebassets"
            if not (self.folder / "shots/shots.json").exists():
                self.download(version)
        self.shots = json.loads((self.folder / "shots/shots.json").read_text(encoding="utf-8"))["shots"]

    def download(self, version: str) -> None:
        url = f"https://api.nuget.org/v3-flatcontainer/{self.ID}/{version}/{self.ID}.{version}.nupkg"
        print(f"Downloading the admin screenshots: {url}")
        with urllib.request.urlopen(url, timeout=60) as response:
            package = zipfile.ZipFile(io.BytesIO(response.read()))
        for name in package.namelist():
            if re.fullmatch(r"staticwebassets/shots/[\w-]+\.(webp|json)", name):
                target = self.folder.parent / name
                target.parent.mkdir(parents=True, exist_ok=True)
                target.write_bytes(package.read(name))

    def view(self, name: str, pins: str, text: str) -> str:
        shot = self.shots.get(name)
        if shot is None:
            warn(f"The admin demo has no screenshot {name}: the book shows its text alone")
            return text
        places = []
        for number, pin in enumerate(pins.split(), 1):
            if box := shot["pins"].get(pin):
                places.append(f"({number}, {max(box['x'] - .005, .016):.4f}, {max(box['y'] - .008, .012):.4f})")
            else:
                warn(f"The admin screenshot {name} has no pin {pin}")
        path = picture(self.folder / shot["src"], f"shot-{name}", 1600)
        return f"#shot({string(path)}, alt: {string(shot.get('alt') or '')}, pins: ({', '.join(places)}{',' if places else ''}))[\n{text}\n]"


# ---- The book --------------------------------------------------------------------------------------------------------


def git_date() -> datetime.date:
    """The day the docs last changed, so that building the same docs twice gives the same book."""
    try:
        day = subprocess.run(["git", "log", "-1", "--format=%cs", "--", "seed/docs", "seed/plan.yaml"], cwd=REPO,
                             capture_output=True, text=True, check=True).stdout.strip()
        return datetime.date.fromisoformat(day)
    except (OSError, subprocess.CalledProcessError, ValueError):
        return datetime.date.today()


def write_book(version: str, day: datetime.date) -> None:
    pages = read_pages()
    docs = pages["docs"]
    quickstart, file = markdown_of(docs.fields["quickstart"])
    pages["quickstart"] = Page("quickstart", None, "Quickstart", body=quickstart, file=file)
    first = docs.fields["groups"][0]["fields"]

    parts: list[tuple[str, str, str, list[Page]]] = [
        ("first-steps", first["title"], first["text"], [pages["quickstart"], pages["tutorial"], *pages["tutorial"].children])
    ]
    for key in PARTS:
        part = pages[key]
        # The editor guide's own page has text to read; the kinds' only introduce their lists.
        own = [replace(part, children=[])] if part.parent == "docs" and key == "admin" else []
        parts.append((key, part.title, part.summary, own + by_group(part.children)))

    chapters = [page for _, _, _, listed in parts for page in listed]
    included = {"docs", *PARTS, *(page.key for page in chapters)}
    included |= {child.key for page in chapters if page.key != "tutorial" for child in page.children}
    converter = Converter(pages, included, Shots(version), read_images())

    def chapter(page: Page, sub: bool = False) -> str:
        body = converter.convert(page, page.body)
        if page.key == "quickstart":
            for shot in docs.fields["quickstartShots"]:
                info = shot["fields"]
                path = picture(SEED / info["picture"]["$asset"][1:], f"quickstart-{shot['key']}", 1600)
                body += f"\n\n#shot({string(path)}, alt: {string(info['picture']['alt'])}, pins: ())[{prose(info['caption'])}]"
        glance = f"[\n{converter.blocks(page.glance)}\n]" if page.glance else "none"
        head = (f"#chapter({string(page.key)}, [{prose(page.title)}], summary: [{prose(page.summary)}], "
                f"group: {string(page.group)}, sub: {str(sub).lower()}, glance: {glance})")
        children = "" if page.key == "tutorial" else "".join("\n\n" + chapter(child, True) for child in page.children)
        return f"{head}\n\n{body}{children}"

    def write() -> str:
        out = []
        for key, title, text, listed in parts:
            label = "editor-guide" if key == "admin" else key  # Its first chapter has the key.
            out.append(f"#part({string(label)}, [{prose(title)}], [{prose(text)}])")
            out += [chapter(page) for page in listed]
        return "\n\n".join(out)

    write()  # Finds every heading.
    problems.clear()
    converter.diagrams = 0
    content = write()

    (BUILD / "main.typ").write_text(
        '#import "/book/book.typ": *\n\n'
        f"#show: book.with(version: {string(version)}, day: datetime(year: {day.year}, month: {day.month}, day: {day.day}), "
        f"intro: [{prose(docs.summary)}])\n\n"
        f"#metadata(none)<docs>\n\n{content}\n",
        encoding="utf-8",
    )
    print(f"{len(parts)} parts, {len(included) - 1 - len(PARTS)} chapters, {converter.diagrams} diagrams")


def main() -> None:
    parser = argparse.ArgumentParser(description="Builds the Aronia book, a PDF of the website's docs.")
    parser.add_argument("-o", "--output", type=Path, default=BOOK / "dist/aronia-book.pdf")
    parser.add_argument("--strict", action="store_true", help="fail when something in the docs could not be converted")
    options = parser.parse_args()

    started = time.monotonic()
    properties = (REPO / "Directory.Packages.props").read_text(encoding="utf-8")
    version = re.search(r"<AroniaVersion>(.*?)</AroniaVersion>", properties)[1]
    day = git_date()
    shutil.rmtree(BUILD / "pictures", ignore_errors=True)
    BUILD.mkdir(exist_ok=True)
    write_book(version, day)
    for problem in problems:
        print(f"Warning: {problem}")
    if problems and options.strict:  # Before the PDF is written, so that a failed build leaves none for the site to serve.
        sys.exit("The docs have text or links the book can't show (above).")

    options.output.parent.mkdir(parents=True, exist_ok=True)
    try:
        # The first build downloads the Typst package that draws the diagrams, into Typst's own cache.
        typst.compile(str(BUILD / "main.typ"), output=str(options.output), root=str(REPO), font_paths=[str(BOOK / "fonts")],
                      ignore_system_fonts=True, timestamp=int(datetime.datetime(day.year, day.month, day.day, tzinfo=datetime.UTC).timestamp()))
    except typst.TypstError as error:
        sys.exit(f"Typst: {error}\n{getattr(error, 'diagnostic', '') or ''}")
    print(f"{options.output} ({options.output.stat().st_size / 1e6:.1f} MB, {time.monotonic() - started:.0f} s)")


if __name__ == "__main__":
    main()
