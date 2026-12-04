"""Validate the assembled SwiftCollections GitHub Pages artifact before upload.

From the repository root, after assembling DocFX and ReportGenerator output:

    python3 .assets/scripts/check-pages.py artifacts/pages

The script checks entry points, rendered guides, and local files and anchors
across the assembled site. External URLs are left to published-link checks.
"""

import argparse
from html.parser import HTMLParser
from pathlib import Path
from urllib.parse import unquote, urljoin, urlsplit


PUBLIC_ROOT = "https://mrdav30.github.io/SwiftCollections/"
PUBLIC_SITE = urlsplit(PUBLIC_ROOT)
GUIDES = Path(__file__).resolve().parents[2] / "docs/site/guides"


class Page(HTMLParser):
    def __init__(self, path):
        super().__init__()
        self.anchors = set()
        self.links = set()
        self.feed(path.read_text(encoding="utf-8-sig"))
        self.close()

    def handle_starttag(self, tag, attrs):
        attrs = dict(attrs)
        if attrs.get("id"):
            self.anchors.add(attrs["id"])
        if tag == "a" and attrs.get("name"):
            self.anchors.add(attrs["name"])
        link = attrs.get("href") if tag in {"a", "link"} else attrs.get("src")
        if link:
            self.links.add(link)


def check_site(site):
    guides = list(GUIDES.rglob("*.md"))
    if not guides:
        raise SystemExit(f"No guide sources found in {GUIDES}")

    required = {
        "index.html",
        "api/SwiftCollections.html",
        "api/SwiftCollections.Query.html",
        "api/SwiftCollections.Query.SwiftFixedBVH-1.html",
        "assets/icon.png",
        "coverage/index.html",
        "coverage/Summary.json",
        "coverage/badge_branchcoverage.svg",
    }
    required.update(
        (Path("guides") / guide.relative_to(GUIDES).with_suffix(".html")).as_posix()
        for guide in guides
    )
    problems = [
        f"Missing Pages file: {route}" for route in required if not (site / route).is_file()
    ]

    pages = {path: Page(path) for path in site.rglob("*.html")}
    for path, page in pages.items():
        route = path.relative_to(site).as_posix()
        for link in page.links:
            authored = urlsplit(link)
            # Resolve links against the project URL, including absolute links back to this site.
            target_url = urlsplit(urljoin(PUBLIC_ROOT + route, link))
            if target_url.netloc != PUBLIC_SITE.netloc or target_url.scheme not in {"http", "https"}:
                continue
            if not target_url.path.startswith(PUBLIC_SITE.path):
                if not (authored.scheme or authored.netloc):
                    problems.append(f"{route} -> {link} (outside the Pages site)")
                continue

            target_route = unquote(target_url.path[len(PUBLIC_SITE.path) :])
            target = (site / target_route).resolve()
            if target.is_dir():
                target /= "index.html"
            if not target.is_relative_to(site) or not target.is_file():
                problems.append(f"{route} -> {link} (missing file)")
            elif target in pages and target_url.fragment:
                if unquote(target_url.fragment) not in pages[target].anchors:
                    problems.append(f"{route} -> {link} (missing anchor)")

    if problems:
        raise SystemExit("\n".join(sorted(problems)))
    print(f"Checked {len(pages)} rendered pages and {len(required)} required files.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("site", type=Path, help="assembled Pages directory")
    check_site(parser.parse_args().site.resolve())
