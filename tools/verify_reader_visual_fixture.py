"""Validate native screenshot artifact integrity, not aesthetic acceptance."""
from pathlib import Path
import sys
from PIL import Image

root = Path(sys.argv[1])
files = sorted(root.glob("*.png"))
for prefix, expected in (("coverage-", 4), ("edition-", 8), ("reader-", 4)):
    if len([p for p in files if p.name.startswith(prefix)]) != expected:
        raise SystemExit(f"Wrong count: {prefix}")
for prefix, expected in (("comparison-", 2), ("timeline-", 4), ("notes-", 4), ("studio-", 4), ("illustration-", 2), ("gallery-", 4), ("startup-", 3), ("a5-", 2)):
    if len([p for p in files if p.name.startswith(prefix)]) != expected:
        raise SystemExit(f"Wrong research screenshot count: {prefix}")
for screen in ("notes", "timeline", "gallery"):
    for theme in ("Ιβουάρ", "Σκοτεινό"):
        wide = root / f"{screen}-{theme}.png"
        compact = root / f"{screen}-compact-{theme}.png"
        with Image.open(wide) as w, Image.open(compact) as c:
            if c.width >= w.width or c.width > 710:
                raise SystemExit(f"Invalid compact viewport: {compact.name}")
for p in files:
    with Image.open(p) as image:
        if image.format != "PNG" or min(image.size) < 280:
            raise SystemExit(f"Invalid visual evidence dimensions: {p.name}")
        rgba = image.convert("RGBA")
        if rgba.getchannel("A").getextrema() != (255, 255):
            raise SystemExit(f"Transparent capture root: {p.name}")
print(f"Verified {len(files)} opaque native fixture PNGs; not production visual acceptance.")
