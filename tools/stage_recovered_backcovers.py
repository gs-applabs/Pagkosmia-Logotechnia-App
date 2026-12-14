#!/usr/bin/env python3
"""Stage the exact R298 recovered backcovers in a local PGK checkout.
Dry-run by default; --apply copies only missing verified candidates. Never pushes,
overwrites existing different bytes, approves artwork, or edits the corpus.
"""
import argparse
import hashlib
import json
from pathlib import Path, PurePosixPath
import zipfile

ARCHIVE_SHA = "39d9c7a3f7c00fd8cbc527dfd8a62e21dd9ec30221668f2c67a84de41f37beee"

def digest(data):
    return hashlib.sha256(data).hexdigest()

def stage(repo, archive, apply=False):
    repo = Path(repo).resolve()
    archive = Path(archive).resolve()
    if digest(archive.read_bytes()) != ARCHIVE_SHA:
        raise ValueError("Archive SHA-256 mismatch; refusing to proceed.")
    staging = repo / "data" / "visual-staging"
    manifest = json.loads((staging / "manifest.json").read_text(encoding="utf-8-sig"))
    recovery = json.loads((staging / "R298-binary-recovery.json").read_text(encoding="utf-8-sig"))
    expected = {a["path"]: a for a in recovery["recovered"]["assets"]}
    candidates = {a["path"]: a for a in manifest["assets"]}
    if len(expected) != 32:
        raise ValueError("Unexpected recovery inventory.")
    root = (staging / "assets").resolve()
    if not root.is_relative_to(repo):
        raise ValueError("Staging directory outside checkout.")
    pending = []
    unchanged = []
    with zipfile.ZipFile(archive) as z:
        names = z.namelist()
        if len(names) != len(set(names)) or set(names) != set(expected) | {"recovery-report.json"}:
            raise ValueError("Unexpected ZIP entries.")
        if z.testzip() is not None:
            raise ValueError("Corrupt ZIP.")
        report = json.loads(z.read("recovery-report.json"))
        if len(report["assets"]) != 32:
            raise ValueError("Unexpected report.")
        local = {a["path"]: a for a in report["assets"]}
        for name, a in sorted(expected.items()):
            rel = PurePosixPath(name)
            if rel.is_absolute() or ".." in rel.parts or not name.startswith("covers/") or not name.endswith("-back.webp"):
                raise ValueError("Unsafe path: " + name)
            b = candidates.get(name)
            c = local.get(name)
            if not b or not c or b["role"] != "backcover" or c["role"] != "backcover":
                raise ValueError("Unregistered candidate: " + name)
            if any(x["sha256"] != a["sha256"] or x["bytes"] != a["bytes"] for x in (b, c)):
                raise ValueError("Manifest mismatch: " + name)
            if b["dimensions"] != [1748, 2480] or c["dimensions"] != [1748, 2480]:
                raise ValueError("Wrong dimensions in manifest: " + name)
            data = z.read(name)
            if len(data) != a["bytes"] or digest(data) != a["sha256"] or data[:4] != b"RIFF" or data[8:12] != b"WEBP":
                raise ValueError("Invalid asset: " + name)
            if int.from_bytes(data[4:8], "little") + 8 != len(data):
                raise ValueError("Invalid RIFF length: " + name)
            dest = root.joinpath(*rel.parts)
            if dest.is_symlink() or not dest.resolve().is_relative_to(root):
                raise ValueError("Unsafe destination: " + name)
            if dest.exists():
                if digest(dest.read_bytes()) != a["sha256"]:
                    raise ValueError("Existing different file: " + name)
                unchanged.append(name)
            else:
                pending.append((name, dest, data))
    if apply:
        for name, dest, data in pending:
            dest.parent.mkdir(parents=True, exist_ok=True)
            with dest.open("xb") as f:
                f.write(data)
            if digest(dest.read_bytes()) != expected[name]["sha256"]:
                raise IOError("Readback mismatch: " + name)
    return {"verified": len(expected), "alreadyPresent": len(unchanged),
            "missingBefore": len(pending), "copied": len(pending) if apply else 0,
            "dryRun": not apply, "approval": False, "pushed": False,
            "paths": [name for name, _, _ in pending]}

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo", required=True, type=Path)
    parser.add_argument("--archive", required=True, type=Path)
    parser.add_argument("--apply", action="store_true")
    args = parser.parse_args()
    print(json.dumps(stage(args.repo, args.archive, args.apply), ensure_ascii=False, indent=2))

if __name__ == "__main__":
    main()
