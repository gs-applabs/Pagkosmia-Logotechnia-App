"""Stage local editorial inputs without importing private source or executing data."""
import argparse
import hashlib
import json
from pathlib import Path, PurePosixPath
import re
import shutil

MAX_FILE = 256 * 1024 * 1024
MAX_TOTAL = 8 * 1024 * 1024 * 1024
DERIVED = {"wpf-index.json", "wpf-inventory.json"}

def safe(root, name):
    rel = PurePosixPath(name)
    if not name or rel.is_absolute() or ".." in rel.parts or "\\" in name or ":" in name or not rel.parts:
        raise ValueError("Unsafe path: " + name)
    root = root.resolve(strict=True)
    path = root
    for part in rel.parts:
        path = path / part
        if path.is_symlink() or path.is_junction():
            raise ValueError("Linked editorial input: " + name)
    if not path.resolve().is_relative_to(root):
        raise ValueError("Path outside input: " + name)
    return path

def digest(path):
    with path.open("rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()

def copy_one(source, target, total):
    if not source.is_file() or source.is_symlink() or source.is_junction():
        raise ValueError("Missing or linked input: " + str(source))
    n = source.stat().st_size
    if n > MAX_FILE or total + n > MAX_TOTAL:
        raise ValueError("Editorial staging quota exceeded")
    if target.exists():
        if target.is_file() and not target.is_symlink() and not target.is_junction() and digest(source) == digest(target):
            return total + n
        raise ValueError("Refusing to overwrite differing staged file: " + str(target))
    target.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(source, target)
    if digest(source) != digest(target):
        raise ValueError("Staging hash mismatch")
    return total + n

def stage_editorial(source, target):
    source, target = source.resolve(strict=True), target.resolve(strict=True)
    pinned = json.loads((target / "consolidated-manifest.json").read_text(encoding="utf-8-sig"))
    external = json.loads(safe(source, "consolidated-manifest.json").read_text(encoding="utf-8-sig"))
    if external != pinned:
        raise ValueError("Editorial base differs from public canonical manifest")
    total = 0
    for name in ("translation-queue.json", "github-translation-sync.json"):
        total = copy_one(safe(source, name), target / name, total)
    for folder in ("translation-patches", "translation-recovery"):
        path = safe(source, folder)
        if not path.is_dir():
            raise ValueError("Missing editorial folder: " + folder)
        for f in sorted(path.iterdir()):
            if re.fullmatch(r"R[0-9]+\.json", f.name):
                total = copy_one(safe(source, folder + "/" + f.name), target / folder / f.name, total)
    folder = "visual-staging/interior-pass31"
    bundle = safe(source, folder)
    if not bundle.is_dir():
        raise ValueError("Missing staged illustration bundle")
    for f in sorted(bundle.iterdir()):
        if f.suffix.lower() in {".json", ".webp", ".png", ".jpg", ".jpeg"}:
            total = copy_one(safe(source, folder + "/" + f.name), target / folder / f.name, total)
    synopsis = "visual-staging/synopses/SYN01-complete-117.json"
    total = copy_one(safe(source, synopsis), target / synopsis, total)
    print("PASS local editorial input staged; executable scripts and unrelated files excluded")

def stage_corpus(source, target):
    source = source.resolve(strict=True)
    if target.exists():
        raise ValueError("Corpus staging destination must be absent")
    # Script resides in the temporary build tree; its data manifest is canonical.
    pinned = json.loads((Path(__file__).resolve().parents[1] / "data/consolidated-manifest.json").read_text(encoding="utf-8-sig"))
    total = 0
    for name, expected in sorted(pinned["files"].items()):
        path = safe(source, name)
        if name not in DERIVED and digest(path) != expected:
            raise ValueError("Pinned corpus hash mismatch: " + name)
        total = copy_one(path, target / PurePosixPath(name), total)
    print("PASS staged pinned corpus:", pinned["corpus"], len(pinned["files"]), "files")

if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--stage-corpus", action="store_true")
    p.add_argument("source", type=Path)
    p.add_argument("target", type=Path)
    args = p.parse_args()
    (stage_corpus if args.stage_corpus else stage_editorial)(args.source, args.target)
