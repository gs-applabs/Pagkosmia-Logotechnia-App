#!/usr/bin/env python3
"""Stage exact recovered R7 media from the immutable central GitHub checkout.
No conversion or approval. No writes to the approved application intro.
"""
import argparse
import hashlib
import json
from pathlib import Path
import shutil
import subprocess

CENTRAL_COMMIT = "df6ce0d2744a4029f0b09a68c515217c1aa2a6f1"
PINS = {
    "Literature.mp4": ("intro.mp4", 7270754, "30261d3d88076f42dcb64f5696db35eeab306af1e4fb2e64a806a2d2c9b37ab3"),
    "posters/Literature.png": ("poster-clean.png", 635954, "fecd1bcb42b1970651f38086856e59a30faaf3e68e54337fcd9389ae40e4ae5c"),
}
ROOT = Path(__file__).resolve().parents[2]


def verify(data, size, digest):
    if len(data) != size or hashlib.sha256(data).hexdigest() != digest:
        raise ValueError("R7 source bytes differ")


def stage(central, player, output):
    central, player, output = central.resolve(), player.resolve(), output.resolve()
    if output.exists():
        raise ValueError("Use a new isolated R7 review output directory")
    if output.is_relative_to(player) or output.is_relative_to(ROOT / "tools/intro/master"):
        raise ValueError("Never overwrite the approved intro")
    actual = subprocess.check_output(["git", "-C", str(central), "rev-parse", "HEAD"], text=True).strip()
    if actual != CENTRAL_COMMIT:
        raise ValueError("Wrong central R7 commit")
    media = {}
    for source, (name, size, digest) in PINS.items():
        # Read exact tracked objects, not a possibly modified worktree.
        data = subprocess.check_output(["git", "-C", str(central), "show", f"{CENTRAL_COMMIT}:assets/intro-r7/{source}"])
        verify(data, size, digest)
        media[name] = data
    html = (player / "index.html").read_bytes()
    marker = b'src="intro.webm"'
    if html.count(marker) != 1:
        raise ValueError("Existing player source contract changed")
    files = {**media, "index.html": html.replace(marker, b'src="intro.mp4"'),
             "intro.css": (player / "intro.css").read_bytes(),
             "intro.js": (player / "intro.js").read_bytes()}
    output.mkdir(parents=True, exist_ok=False)
    try:
        for name, data in files.items():
            (output / name).write_bytes(data)
        receipt = {"centralCommit": CENTRAL_COMMIT, "scope": "review-only; older emblem; not approved for distribution",
                   "files": {name: {"sha256": hashlib.sha256(data).hexdigest(), "bytes": len(data)} for name, data in files.items()}}
        (output / "review-receipt.json").write_text(json.dumps(receipt, indent=2)+"\n", encoding="utf-8")
    except Exception:
        shutil.rmtree(output)
        raise
    print("R7 exact central media staged: 2/2 pins; review only")


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--central", required=True, type=Path)
    p.add_argument("--out", required=True, type=Path)
    a = p.parse_args()
    stage(a.central, ROOT / "PGK.Desktop.Wpf/Intro", a.out)
