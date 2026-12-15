#!/usr/bin/env python3
"""Build a candidate-only import ZIP from the exact 32 recovered WebP files.
Does not approve art, mutate a corpus, or overwrite an existing output.
"""
import argparse
import hashlib
import io
import json
from pathlib import Path, PurePosixPath
import zipfile
from PIL import Image

ARCHIVE_SHA256 = "39d9c7a3f7c00fd8cbc527dfd8a62e21dd9ec30221668f2c67a84de41f37beee"

def digest(data):
    return hashlib.sha256(data).hexdigest()

def validate(manifest, active):
    assets = manifest["assets"]
    records = manifest["backcover_records"]
    if len(assets) != 32 or len(records) != 32 or manifest["frontcover_records"]:
        raise ValueError("Unexpected candidate count")
    paths = {a["path"]: a for a in assets}
    if len(paths) != 32 or len({a["sha256"] for a in assets}) != 32:
        raise ValueError("Duplicate candidate")
    if len({r["work"] for r in records}) != 32 or {r["back_cover"] for r in records} != set(paths):
        raise ValueError("Invalid mapping")
    for a in assets:
        path = a["path"]
        rel = PurePosixPath(path)
        if rel.is_absolute() or ".." in rel.parts or "\\" in path or ":" in path or not path.startswith("covers/") or not path.endswith("-back.webp"):
            raise ValueError("Unsafe path: " + path)
        if a["role"] != "backcover" or a["dimensions"] != [1748, 2480] or a not in active["assets"]:
            raise ValueError("Asset manifest mismatch: " + path)
    for r in records:
        a = paths[r["back_cover"]]
        if r not in active["backcover_records"] or r["status"] != "candidate" or r["sha256"] != a["sha256"] or len(r["synopsis"]) != 2 or not all(isinstance(s, str) and s.strip() for s in r["synopsis"]):
            raise ValueError("Record mismatch: " + r["work"])
    return paths

def build(repo, archive, output):
    repo, archive, output = map(lambda p: Path(p).resolve(), (repo, archive, output))
    if output.exists():
        raise FileExistsError(output)
    root = repo / "data" / "visual-staging"
    active = json.loads((root / "manifest.json").read_text(encoding="utf-8-sig"))
    manifest = json.loads((root / "R337-recovered-import-manifest.json").read_text(encoding="utf-8-sig"))
    paths = validate(manifest, active)
    if digest(archive.read_bytes()) != ARCHIVE_SHA256:
        raise ValueError("Unexpected recovery archive hash")
    payload = {}
    with zipfile.ZipFile(archive) as z:
        names = z.namelist()
        if len(names) != len(set(names)) or set(names) != set(paths) | {"recovery-report.json"} or z.testzip() is not None:
            raise ValueError("Invalid recovery ZIP")
        for path, a in paths.items():
            raw = z.read(path)
            if digest(raw) != a["sha256"] or len(raw) != a["bytes"]:
                raise ValueError("Invalid bytes: " + path)
            with Image.open(io.BytesIO(raw)) as im:
                im.load()
                if im.format != "WEBP" or im.size != (1748, 2480):
                    raise ValueError("Invalid WebP: " + path)
            payload[path] = raw
    # Exclusive creation; clean up only a partially written new output.
    with output.open("xb") as file:
        try:
            with zipfile.ZipFile(file, "w", compression=zipfile.ZIP_DEFLATED) as z:
                z.writestr("manifest.json", json.dumps(manifest, ensure_ascii=False, indent=2) + "\n")
                for path, raw in sorted(payload.items()):
                    z.writestr(path, raw)
        except Exception:
            file.close()
            output.unlink()
            raise
    return {"assets": len(payload), "candidateOnly": True, "approvalGranted": False, "corpusMutated": False, "output": str(output), "sha256": digest(output.read_bytes())}

if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--repo", required=True, type=Path)
    p.add_argument("--archive", required=True, type=Path)
    p.add_argument("--output", required=True, type=Path)
    a = p.parse_args()
    print(json.dumps(build(a.repo, a.archive, a.output), ensure_ascii=False, indent=2))
