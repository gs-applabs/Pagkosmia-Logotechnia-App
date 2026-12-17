"""Prepare hash-checked WPF images outside the immutable corpus."""
import hashlib
import json
import sys
from pathlib import Path
from PIL import Image, ImageOps

ROOT = Path(__file__).resolve().parents[1]
VIS = ROOT / "data/visual-staging"


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def entries():
    for book in read(VIS / "illustration-pass43/catalog.json")["books"]:
        for item in book["assets"]:
            yield dict(item, work=book["work"])
    for folder in sorted(VIS.glob("reader-*")):
        path = folder / "registry.json"
        if not path.exists():
            path = folder / "manifest.json"
        if path.exists():
            for job in read(path).get("jobs", []):
                if job.get("repositoryPath"):
                    yield dict(job, role="interior")


def build(out):
    out.mkdir(parents=True, exist_ok=True)
    records, skipped = {}, []
    for row in entries():
        key = (row["work"], row["role"], row["sha256"])
        path = (ROOT / row["repositoryPath"]).resolve()
        if not path.is_relative_to(VIS.resolve()) or not path.is_file():
            skipped.append(row["repositoryPath"])
            continue
        digest = hashlib.sha256(path.read_bytes()).hexdigest()
        if digest != row["sha256"]:
            raise ValueError(f"Image hash mismatch: {path}")
        target = out / (digest + ".png")
        if not target.exists():
            with Image.open(path) as src:
                image = ImageOps.exif_transpose(src).convert("RGB")
                image.thumbnail((1536, 2304), Image.Resampling.LANCZOS)
                tmp = target.with_suffix(".tmp")
                image.save(tmp, format="PNG")
                tmp.replace(target)
        records[key] = dict(Work=key[0], Role=key[1], File=target.name,
                            Anchor=row.get("anchor") or "", Caption=row.get("caption") or "",
                            Hashes=[row[k] for k in ("anchor_greek_sha256", "reader_sha256", "preview_sha256") if row.get(k)])
    (out / "index.json").write_text(json.dumps(list(records.values()), ensure_ascii=False), encoding="utf-8")
    print(f"Reader images: {len(records)}; unavailable paths: {len(skipped)}")
    for path in skipped:
        print("WARNING: Missing reader image", path)


if __name__ == "__main__":
    build(Path(sys.argv[1]))
