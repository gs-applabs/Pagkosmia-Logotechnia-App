"""Validate native screenshot artifact integrity, not aesthetic acceptance."""
from pathlib import Path
import sys
from PIL import Image

root = Path(sys.argv[1])
files = sorted(root.glob("*.png"))
for prefix in ("coverage-", "edition-", "reader-"):
    if len([p for p in files if p.name.startswith(prefix)]) != 4:
        raise SystemExit(f"Wrong count: {prefix}")
for prefix in ("comparison-", "timeline-", "notes-", "a5-"):
    if len([p for p in files if p.name.startswith(prefix)]) != 2:
        raise SystemExit(f"Wrong research screenshot count: {prefix}")
for p in files:
    with Image.open(p) as image:
        if image.format != "PNG" or min(image.size) < 280:
            raise SystemExit(f"Invalid visual evidence dimensions: {p.name}")
        rgba = image.convert("RGBA")
        if rgba.getchannel("A").getextrema() != (255, 255):
            raise SystemExit(f"Transparent capture root: {p.name}")
print(f"Verified {len(files)} opaque native fixture PNGs; not production visual acceptance.")
