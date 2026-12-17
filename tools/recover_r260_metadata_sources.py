"""Recover seven exact R260 metadata members from authorized local sources.

Unlike a whole-corpus migration, this requires only the seven pinned members.
Accepts multiple installed/extracted corpus roots and existing ZIP backups;
each member is validated independently. Optional gh download uses the user's
existing authorized session and the exact historical asset. No publication.
"""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess
import tempfile
import zipfile

try:
    from .recover_r260_reader_index import ARCHIVE_BYTES, ARCHIVE_SHA256, MAX_MEMBER_BYTES, PINS, require, sha, strict_json
except ImportError:
    from recover_r260_reader_index import ARCHIVE_BYTES, ARCHIVE_SHA256, MAX_MEMBER_BYTES, PINS, require, sha, strict_json

REPO = "gs-applabs/Pagkosmia-Logotechnia"
ASSET = "PGK-R260-data.zip"
ASSET_ID = 822254937


def archive_exact(path):
    if path.stat().st_size != ARCHIVE_BYTES:
        return False
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest() == ARCHIVE_SHA256


def download_exact(directory):
    dest = directory / ASSET
    commands = [
        ["gh", "release", "download", "data-r260", "--repo", REPO,
         "--pattern", ASSET, "--output", str(dest)],
        ["gh", "api", "-H", "Accept: application/octet-stream",
         f"repos/{REPO}/releases/assets/{ASSET_ID}"],
    ]
    for i, command in enumerate(commands):
        try:
            if i == 0:
                subprocess.run(command, check=True, timeout=900)
            else:
                with dest.open("xb") as stream:
                    subprocess.run(command, stdout=stream, check=True, timeout=900)
            if dest.is_file() and archive_exact(dest):
                return dest
        except (OSError, subprocess.SubprocessError):
            pass
        dest.unlink(missing_ok=True)
    raise ValueError("Authorized download did not produce the exact R260 archive")


def recover(sources, output, allow_download=False):
    output = Path(output).absolute()
    require(not output.exists() and not output.is_symlink(), "Output must be new")
    require(output.parent.is_dir(), "Output parent must exist")
    sources = [Path(p).resolve(strict=True) for p in sources]
    require(all(not output.resolve().is_relative_to(p) for p in sources if p.is_dir()),
            "Output must be outside source corpus directories")
    require(sources or allow_download, "Supply at least one source or --download")
    recovered = {}
    observations = []
    archive_verified = False

    def consider(name, raw, source_number):
        actual = sha(raw)
        if actual != PINS[name]:
            observations.append({"source": source_number, "member": name, "status": "different", "sha256": actual})
            return
        strict_json(raw)
        observations.append({"source": source_number, "member": name, "status": "exact"})
        recovered.setdefault(name, raw)

    def scan(path, number):
        nonlocal archive_verified
        if path.is_dir():
            require(not (path / "CI-FIXTURE.txt").exists(), "Synthetic corpus rejected")
            for name in PINS:
                target = path.joinpath(*name.split("/"))
                if not target.is_file():
                    observations.append({"source": number, "member": name, "status": "missing"})
                    continue
                require(target.resolve().is_relative_to(path) and not target.is_symlink()
                        and not any(p.is_symlink() or p.is_junction() for p in target.parents if p != path and p.is_relative_to(path)),
                        "Linked/outside metadata member")
                with target.open("rb") as stream:
                    raw = stream.read(MAX_MEMBER_BYTES + 1)
                require(len(raw) <= MAX_MEMBER_BYTES, "Oversized metadata member")
                consider(name, raw, number)
        elif path.is_file():
            if archive_exact(path):
                archive_verified = True
            with zipfile.ZipFile(path) as z:
                names = z.namelist()
                require(len(names) == len(set(names)), "Duplicate ZIP member")
                require("CI-FIXTURE.txt" not in names, "Synthetic corpus rejected")
                for name in PINS:
                    if name not in names:
                        observations.append({"source": number, "member": name, "status": "missing"})
                        continue
                    info = z.getinfo(name)
                    require(not info.is_dir() and info.file_size <= MAX_MEMBER_BYTES, "Unexpected metadata member size")
                    consider(name, z.read(info), number)
        else:
            raise ValueError("Unsupported source")

    for number, path in enumerate(sources, 1):
        scan(path, number)
    if allow_download and set(recovered) != set(PINS):
        with tempfile.TemporaryDirectory(prefix="pgk-r260-authorized-") as tmp:
            scan(download_exact(Path(tmp)), len(sources) + 1)

    report = {
        "schema": "pgk-r260-multi-source-metadata-v1", "revision": "R260",
        "originalArchiveRehashed": archive_verified,
        "expectedMembers": len(PINS), "exactMembers": len(recovered),
        "missingExactMembers": sorted(set(PINS) - set(recovered)),
        "members": {name: {"sha256": sha(raw), "bytes": len(raw)} for name, raw in sorted(recovered.items())},
        "observations": observations, "productionR376Verified": False,
        "editorialCertification": False, "distributionApproved": False,
    }
    if "wpf-index.json" in recovered:
        works = strict_json(recovered["wpf-index.json"])["Works"]
        require(isinstance(works, list) and all(isinstance(w, dict) for w in works), "Invalid works")
        ids = [w.get("Id") for w in works]
        paths = [w["Path"] for w in works if w.get("Path")]
        require(all(isinstance(x, str) and x.strip() for x in ids) and len(ids) == len(set(ids)),
                "Invalid or duplicate work IDs")
        require(len(paths) == len(set(paths)), "Duplicate work paths")
        report.update(catalogueEntries=len(works), nonemptyWorkPaths=len(paths))
    # A partial recovery is useful, but never installed as a reader index.
    # Preserve the exact bytes under a separate evidence directory.
    output.mkdir(exist_ok=False)
    for name, raw in sorted(recovered.items()):
        dest = output / "exact-members" / name
        dest.parent.mkdir(parents=True, exist_ok=True)
        with dest.open("xb") as stream:
            stream.write(raw)
        require(sha(dest.read_bytes()) == PINS[name], "Output hash mismatch")
    with (output / "recovery-evidence.json").open("x", encoding="utf-8") as stream:
        json.dump(report, stream, ensure_ascii=False, indent=2)
        stream.write("\n")
    return report


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    parser.add_argument("--source", type=Path, action="append", default=[])
    parser.add_argument("--download", action="store_true", help="Use existing authorized gh session")
    args = parser.parse_args()
    result = recover(args.source, args.output, args.download)
    print(json.dumps({k: v for k, v in result.items() if k != "observations"}, ensure_ascii=False, indent=2))
    raise SystemExit(0 if result["exactMembers"] == result["expectedMembers"] else 2)
