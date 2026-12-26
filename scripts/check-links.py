#!/usr/bin/env python3
"""Check the site's internal links: every page, every link, every #anchor.

Usage: scripts/check-links.py [base URL, default http://localhost:5280]

Start from the sitemap and the front page, crawl every same-origin HTML page, and check that each internal link
(an <a href> on the same origin) answers 200 and, when it carries a #fragment, that the target page has an element
with that id. The Markdown views (each page's rel="alternate" .md, and /llms.txt) are checked the same
way for their links, without fragments' ids, which Markdown doesn't carry.

Key links (aronia:$key) can't break, because the seed refuses an unknown key, but anchors can: a heading's anchor is
made from its text, so rewording a heading breaks every link to it. Hand-written paths and a Link field's anchor aren't
checked anywhere else either; a peek card's data-peek-href is checked with the page's links. A link that answers through a redirect is reported as a warning: it works, but should
point at the page itself.

Stdlib only. Exits 1 when a link is broken.
"""

from __future__ import annotations

import sys
import urllib.error
import urllib.parse
import urllib.request
import xml.etree.ElementTree as ET
from html.parser import HTMLParser
import re

BASE = (sys.argv[1] if len(sys.argv) > 1 else "http://localhost:5280").rstrip("/")
ORIGIN = urllib.parse.urlsplit(BASE)._replace(path="", query="", fragment="").geturl()
# Paths the host serves that aren't site pages: the admin and the APIs.
SKIP = ("/admin", "/api/", "/auth/", "/oauth/", "/mcp", "/.well-known/", "/__aronia/")
CODE = re.compile(r"^```.*?^```|`[^`\n]*`", re.S | re.M)  # fenced blocks and code spans: their text isn't links
MARKDOWN_LINK = re.compile(r"\]\(<?([^)\s>]+)>?(?:\s+\"[^\"]*\")?\)")


class Page(HTMLParser):
    """The ids and the links of one HTML page."""

    def __init__(self) -> None:
        super().__init__(convert_charrefs=True)
        self.ids: set[str] = set()
        self.links: list[str] = []
        self.peek_links: list[str] = []
        self.alternates: list[str] = []

    def handle_starttag(self, tag: str, attrs: list[tuple[str, str | None]]) -> None:
        a = dict(attrs)
        if a.get("id"):
            self.ids.add(a["id"])  # type: ignore[arg-type]
        if tag == "a" and a.get("name"):
            self.ids.add(a["name"])  # type: ignore[arg-type]
        if tag == "a" and a.get("href"):
            self.links.append(a["href"])  # type: ignore[arg-type]
        if a.get("data-peek-href"):
            self.peek_links.append(a["data-peek-href"])  # type: ignore[arg-type]
        if tag == "link" and a.get("rel") == "alternate" and a.get("type") == "text/markdown" and a.get("href"):
            self.alternates.append(a["href"])  # type: ignore[arg-type]


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *args, **kwargs):  # noqa: ANN002, ANN003
        return None


opener = urllib.request.build_opener(NoRedirect)


def fetch(url: str, hops: int = 5) -> tuple[int, str, str, bool]:
    """(status, final URL, body, redirected), following up to a few same-origin redirects."""
    redirected = False
    for _ in range(hops):
        try:
            with opener.open(urllib.request.Request(url, headers={"User-Agent": "aronia-link-check"}), timeout=30) as r:
                return r.status, url, r.read().decode("utf-8", "replace"), redirected
        except urllib.error.HTTPError as e:
            if e.code in (301, 302, 303, 307, 308) and e.headers.get("Location"):
                url = urllib.parse.urljoin(url, e.headers["Location"])
                redirected = True
                if not same_origin(url):
                    return e.code, url, "", redirected  # a redirect off the site: report it, don't follow it
                continue
            return e.code, url, "", redirected
        except urllib.error.URLError as e:
            sys.exit(f"Can't reach {url}: {e.reason}. Is the site running (dotnet aronia dev)?")
    return 0, url, "", redirected


def same_origin(url: str) -> bool:
    parts = urllib.parse.urlsplit(url)
    return f"{parts.scheme}://{parts.netloc}" == ORIGIN


def internal(url: str) -> bool:
    return urllib.parse.urlsplit(url).scheme in ("http", "https") and same_origin(url) and not urllib.parse.urlsplit(url).path.startswith(SKIP)


pages: dict[str, Page | None] = {}  # URL without fragment → parsed page (None: not HTML or not 200)
statuses: dict[str, tuple[int, bool]] = {}
finals: dict[str, str] = {}  # URL → where it ended up after redirects, for resolving its relative links
checked = 0
broken: list[str] = []
warnings: list[str] = []


def load(url: str) -> Page | None:
    if url in pages:
        return pages[url]
    status, final, body, redirected = fetch(url)
    statuses[url] = (status, redirected)
    finals[url] = final
    page = None
    if status == 200 and "<html" in body[:2000].lower():
        page = Page()
        page.feed(body)
    pages[url] = page
    return page


def check(source: str, href: str, fragments: bool = True) -> None:
    global checked
    url = urllib.parse.urljoin(finals.get(source, source), href)
    if href.startswith("aronia:"):
        broken.append(f"{source}: {href} is an unresolved internal link")
        return
    if url.startswith(("http://localhost", "http://127.0.0.1")) and not same_origin(url):
        # Links on a local host at another port or name: the site's configured origin isn't the base URL, so they'd
        # silently count as external.
        warnings.append(f"{source}: {href} is on another origin than {ORIGIN}; is the site's Origin set to it?")
    if not internal(url):
        return
    checked += 1
    target, _, fragment = url.partition("#")
    page = load(target)
    status, redirected = statuses[target]
    if status != 200:
        broken.append(f"{source}: {href} answers {status}")
        return
    if redirected:
        warnings.append(f"{source}: {href} redirects; link to the page itself")
    if fragments and fragment and (page is None or urllib.parse.unquote(fragment) not in page.ids):
        broken.append(f"{source}: {href} has no element with id \"{fragment}\"")


# Start from the sitemap and the front page.
queue: list[str] = [f"{BASE}/"]
status, _, sitemap, _ = fetch(f"{BASE}/sitemap.xml")
if status != 200:
    sys.exit(f"{BASE}/sitemap.xml answers {status}: is the site seeded?")
locs = [loc.text.strip() for loc in ET.fromstring(sitemap).iter() if loc.tag.endswith("loc") and loc.text]
foreign = [loc for loc in locs if not same_origin(loc)]
if foreign:
    sys.exit(f"The sitemap lists {foreign[0]}, not on {ORIGIN}: run against the site's configured origin, or nothing would be checked.")
queue += locs
# The docs search's results page links each result to the heading its match is under: a few searches check those anchors.
queue += [f"{BASE}/search?q={q}" for q in ("redirect", "changeset", "webhook", "plan", "install", "preview+tok")]
markdown = [f"{BASE}/llms.txt"]

seen: set[str] = set()
while queue:
    url = urllib.parse.urljoin(BASE, queue.pop(0)).partition("#")[0]
    if url in seen or not internal(url):
        continue
    seen.add(url)
    page = load(url)
    if page is None:
        if statuses[url][0] != 200:
            broken.append(f"(sitemap or crawl): {url} answers {statuses[url][0]}")
        continue
    markdown += [urllib.parse.urljoin(url, alt) for alt in page.alternates]
    for href in page.links:
        check(url, href)
        queue.append(urllib.parse.urljoin(finals.get(url, url), href))
    for href in page.peek_links:
        check(url, href)

for url in dict.fromkeys(markdown):
    status, _, body, _ = fetch(url)
    if status != 200:
        broken.append(f"(Markdown view): {url} answers {status}")
        continue
    for href in MARKDOWN_LINK.findall(CODE.sub("", body)):
        check(url, href, fragments=False)

for line in sorted(set(warnings)):
    print(f"warning: {line}")
for line in sorted(set(broken)):
    print(f"broken: {line}")
print(f"Checked {checked} links on {len(seen)} pages and {len(set(markdown))} Markdown views: {len(set(broken))} broken, {len(set(warnings))} warnings.")
# A crawl that found next to nothing means the site isn't what we think it is (unseeded, or another origin), not that
# every link is fine.
MIN_PAGES = 10
if len(seen) < MIN_PAGES:
    print(f"Only {len(seen)} pages found (expected at least {MIN_PAGES}): is the site seeded?")
    sys.exit(1)
sys.exit(1 if broken else 0)
