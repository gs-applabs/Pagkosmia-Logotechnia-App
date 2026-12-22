"""Prepare hash-checked WPF images outside the immutable corpus."""
import hashlib
import json
import argparse
from collections import Counter, defaultdict
from pathlib import Path
import re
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



def audit(out):
    """Check all actual staged source bytes, without generating or approving art."""
    out.mkdir(parents=True, exist_ok=True)
    rows = list(entries())
    by_file = defaultdict(list)
    for row in rows:
        by_file[row["repositoryPath"]].append(row)
    checks = {}
    for relative, group in sorted(by_file.items()):
        problems = []
        path = (ROOT / relative).resolve()
        result = {"path": relative, "references": len(group), "problems": problems}
        checks[relative] = result
        if not path.is_relative_to(VIS.resolve()) or not path.is_file():
            problems.append("missing-or-unsafe-path")
            continue
        try:
            raw = path.read_bytes()
            digest = hashlib.sha256(raw).hexdigest()
            result.update(sha256=digest, bytes=len(raw))
            if any(not re.fullmatch(r"[a-fA-F0-9]{64}", str(r.get("sha256", "")))
                   or r["sha256"].lower() != digest for r in group):
                problems.append("source-sha256-mismatch")
            with Image.open(path) as image:
                result.update(format=image.format, dimensions=list(image.size))
                image.load()
                if any(r.get("dimensions") != list(image.size) for r in group):
                    problems.append("declared-dimensions-mismatch")
        except (OSError, ValueError, Image.DecompressionBombError) as ex:
            problems.append("unreadable-image")
            result["errorType"] = type(ex).__name__
    by_work = defaultdict(Counter)
    role_counts = defaultdict(Counter)
    identities = defaultdict(list)
    for row in rows:
        work, role = row["work"], row["role"]
        valid = not checks[row["repositoryPath"]]["problems"]
        # Approval is only an explicit manifest assertion. Even true cannot prove
        # independent editorial review, rights or installed corpus acceptance.
        approval = ("explicit-true" if row.get("approved") is True else
                    "explicit-false" if row.get("approved") is False else "unspecified")
        for group in (by_work[work], role_counts[role]):
            group["references"] += 1
            group["byteAndDimensionVerified"] += int(valid)
            group[approval] += 1
            group["flaggedReview"] += int(bool(row.get("review_flags")))
        identities[(work, role, row["sha256"])].append(row)
    report = {
        "schema": "pgk-reader-art-audit-v1",
        "scope": "staged preview sources only; no approval, rights, corpus or release certification",
        "sourceCommit": __import__("os").environ.get("GITHUB_SHA"),
        "references": len(rows),
        "distinctFiles": len(checks),
        "verifiedFiles": sum(not x["problems"] for x in checks.values()),
        "filesWithIssues": sum(bool(x["problems"]) for x in checks.values()),
        "uniqueWorkRoleDigestIdentities": len(identities),
        "repeatedReferences": len(rows) - len(identities),
        "roles": {k: dict(v) for k, v in sorted(role_counts.items())},
        "works": {k: dict(v) for k, v in sorted(by_work.items())},
        "files": list(checks.values()),
        "reviewPending": True,
    }
    (out / "artwork-audit.json").write_text(
        json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"Preview artwork audit: {report['verifiedFiles']}/{report['distinctFiles']} verified; "
          f"{report['references']} references; {report['filesWithIssues']} issues")
    return report


def merge_registry_rows(rows):
    """One image per work/role/digest, with only compatible anchor evidence."""
    groups = defaultdict(list)
    for row in rows:
        groups[(row["work"], row["role"], row["sha256"])].append(row)
    for key, group in groups.items():
        anchors = {r.get("anchor") for r in group if r.get("anchor")}
        conflict = len(anchors) > 1
        anchor = next(iter(anchors)) if len(anchors) == 1 else ""
        relevant = [r for r in group if (r.get("anchor") or "") == anchor]
        hashes = sorted({r[k] for r in relevant for k in
                         ("anchor_greek_sha256", "reader_sha256", "preview_sha256")
                         if r.get(k) and re.fullmatch(r"[a-fA-F0-9]{64}", r[k])})
        caption = next((r["caption"] for r in relevant if r.get("caption")),
                       next((r["caption"] for r in group if r.get("caption")), ""))
        yield key, group, dict(Work=key[0], Role=key[1], File=key[2]+".png",
                               Anchor=anchor, Caption=caption, Hashes=hashes,
                               AnchorConflict=conflict)


def build(out):
    out.mkdir(parents=True, exist_ok=True)
    records, skipped = {}, []
    valid = []
    for row in entries():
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
        valid.append(row)
    for key, group, record in merge_registry_rows(valid):
        records[key] = record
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
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--fixture-corpus", type=Path)
    mode.add_argument("--audit-only", action="store_true")
    args = parser.parse_args()
    if args.audit_only:
        report = audit(args.out)
        if report["filesWithIssues"]:
            raise SystemExit("Preview artwork integrity issues; see artwork-audit.json")
    elif args.fixture_corpus is None:
        build(args.out)
    else:
        build_fixture(args.out, args.fixture_corpus)
