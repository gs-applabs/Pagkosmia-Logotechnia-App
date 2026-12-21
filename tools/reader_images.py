"""Prepare hash-checked WPF images outside the immutable corpus."""
import hashlib
import json
import argparse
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


def build_fixture(out, corpus):
    """Generate only explicitly marked synthetic assets; never enumerate VIS."""
    corpus = corpus.resolve()
    marker = corpus / "CI-FIXTURE.txt"
    if not marker.is_file() or marker.read_text(encoding="ascii").strip() != "Synthetic CI data. Never distribute.":
        raise ValueError("An exact CI fixture marker is required")
    book = read(corpus / "cases/gold.json")
    anchor = next(b for b in book["blocks"] if b["id"] == "p1")
    out.mkdir(parents=True, exist_ok=True)
    records = []
    for role, relative, block_id, caption, hashes in [
        ("backcover", "covers/reader-back.png", "", "CI fixture", []),
        ("interior", "figures/plate.png", anchor["id"], "CI fixture — synthetic anchored illustration",
         [hashlib.sha256(anchor["el"].encode("utf-8")).hexdigest()]),
    ]:
        source = (corpus / relative).resolve()
        if not source.is_relative_to(corpus):
            raise ValueError("Fixture image escaped its corpus")
        raw = source.read_bytes()
        digest = hashlib.sha256(raw).hexdigest()
        with Image.open(source) as image:
            if image.format != "PNG":
                raise ValueError("Expected fixture PNG")
            image.verify()
        target = out / (digest + ".png")
        target.write_bytes(raw)
        records.append(dict(Work="cases/gold.json", Role=role, File=target.name, Anchor=block_id,
                            Caption=caption, Hashes=hashes))
    (out / "index.json").write_text(json.dumps(records, ensure_ascii=False), encoding="utf-8")
    print("Reader images: 2 synthetic fixture records; production registry not read")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("out", type=Path)
    parser.add_argument("--fixture-corpus", type=Path)
    args = parser.parse_args()
    if args.fixture_corpus is None:
        build(args.out)
    else:
        build_fixture(args.out, args.fixture_corpus)
