"""Validate the built pages and the contrast pairs used by the design system."""
from html.parser import HTMLParser
from pathlib import Path
from urllib.parse import urlsplit
import json

ROOT = Path(__file__).resolve().parents[1]


class Page(HTMLParser):
    def __init__(self, file):
        super().__init__()
        self.file = file
        self.ids = set()
        self.refs = []
        self.tags = []
        self.feed(file.read_text(encoding="utf-8"))

    def handle_starttag(self, tag, attributes):
        attrs = dict(attributes)
        self.tags.append(tag)
        if "id" in attrs:
            assert attrs["id"] not in self.ids, (self.file, attrs["id"])
            self.ids.add(attrs["id"])
        if tag == "img":
            assert "alt" in attrs, self.file
        for key in ("src","href"):
            if key in attrs:
                self.refs.append(urlsplit(attrs[key]))


def luminance(hex_value):
    channels = [int(hex_value[n:n+2],16)/255 for n in (1,3,5)]
    linear = [c/12.92 if c <= .04045 else ((c+.055)/1.055)**2.4 for c in channels]
    return sum(c*w for c,w in zip(linear,(.2126,.7152,.0722)))


def validate():
    pages = {file.name:Page(file) for file in ROOT.glob("*.html")}
    assert len(pages) == 6
    for page in pages.values():
        for tag in ("main","h1","title"):
            assert page.tags.count(tag) == 1, (page.file, tag)
        for ref in page.refs:
            if ref.netloc or ref.scheme:
                continue
            target = page.file.parent / ref.path if ref.path else page.file
            assert target.is_file(), target
            if ref.fragment:
                assert ref.fragment in pages[target.name].ids, (page.file, ref)

    palette = json.loads((ROOT/"design-system/tokens.json").read_text())["color"]
    pairs = [("ink","paper",4.5),("muted","paper",4.5),("accent","paper",4.5),
             ("on-accent","accent",4.5),("on-carbon","carbon",4.5),("dim","carbon",4.5),
             ("lavender","carbon",4.5),("muted","quiet",4.5),("field","paper",3),
             ("focus","paper",3),("lavender","accent",3)]
    for a,b,minimum in pairs:
        high,low = sorted([luminance(palette[c]["$value"]) for c in (a,b)],reverse=True)
        ratio = (high+.05)/(low+.05)
        assert ratio >= minimum, (a,b,round(ratio,2))
    print(f"Passed: {len(pages)} pages, local links and anchors, image alternatives, {len(pairs)} contrast pairs.")


if __name__ == "__main__":
    validate()

