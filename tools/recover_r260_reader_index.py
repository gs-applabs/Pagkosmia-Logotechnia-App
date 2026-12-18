"""Recover exact historical reader metadata from an authorized local R260 ZIP.

This does not install a corpus, replay R376, publish data, or grant certification.
The output directory must not exist. The original archive is read-only.
"""
import argparse
import hashlib
import json
from pathlib import Path
import tempfile
import zipfile

ARCHIVE_BYTES = 322818484
ARCHIVE_SHA256 = "9f216e9a61103398598e45fcac3ae24641a353b357dcfd0e9387b418377d9ff0"
PINS = {
    "catalog.json": "23d2e3cb3a5569393bb4e7e2dd7031a9307d81e1df1941857d0ee8435dbd001c",
    "classics/catalogue.json": "900b05761facdbc2a7014dbf5d3162983bce518be31f07d8a5ab3e9a85acdeb3",
    "hugo/catalogue.json": "a6bb21b87f2673e1489bb9aadad94628ac565a437031a594ab6ad3cbf3cfedac",
    "lupin/catalogue.json": "3d2b7614d26dff65a53269ae56de6e4de249f4c54eb688dac119f55e951398ef",
    "verne/catalogue.json": "29bae1eadcead3a8441b00e6b14e500cc0e7a382d6f2b73f39c0ea66acc5cb77",
    "wpf-index.json": "fe2e9db153ae4f07267fd3542167983d2579d5bcd397ec97aeb2ee47e4c163dc",
    "wpf-inventory.json": "35409c37d242ac6369182b64342260622ed9a1ae302c4166b297a622325ffb72",
}
MAX_MEMBER_BYTES = 32 * 1024 * 1024


def require(condition, message):
    if not condition:
        raise ValueError(message)


def sha(raw):
    return hashlib.sha256(raw).hexdigest()


def strict_json(raw):
    def pairs(items):
        result = {}
        for key, value in items:
            require(key not in result, "Duplicate JSON key: " + key)
            result[key] = value
        return result
    return json.loads(raw.decode("utf-8-sig"), object_pairs_hook=pairs)


def recover(archive, output):
    archive = Path(archive).resolve(strict=True)
    output = Path(output).absolute()
    require(not output.exists() and not output.is_symlink(), "Output must be new")
    require(output.parent.is_dir(), "Output parent must exist")
    with archive.open("rb") as stream:
        require(archive.stat().st_size == ARCHIVE_BYTES, "Wrong R260 archive size")
        require(hashlib.file_digest(stream, "sha256").hexdigest() == ARCHIVE_SHA256,
                "Wrong R260 archive hash")
        stream.seek(0)
        with zipfile.ZipFile(stream) as z:
            names = z.namelist()
            require(len(names) == len(set(names)), "Duplicate ZIP member")
            files = {}
            for name, expected in PINS.items():
                info = z.getinfo(name)
                require(not info.is_dir() and info.file_size <= MAX_MEMBER_BYTES,
                        "Unexpected member size: " + name)
                raw = z.read(info)
                require(sha(raw) == expected, "Wrong member hash: " + name)
                strict_json(raw)
                files[name] = raw
    index = strict_json(files["wpf-index.json"])
    inventory = strict_json(files["wpf-inventory.json"])
    works = index["Works"]
    require(isinstance(works, list) and all(isinstance(w, dict) for w in works),
            "Unexpected work records")
    ids = [w.get("Id") for w in works]
    paths = [w.get("Path") for w in works if w.get("Path")]
    require(all(isinstance(x, str) and x.strip() for x in ids), "Blank work ID")
    require(len(ids) == len(set(ids)), "Duplicate work ID")
    require(len(paths) == len(set(paths)), "Duplicate work path")
    report = {
        "schema": "pgk-exact-historical-index-recovery-v1",
        "revision": "R260",
        "archiveSha256": ARCHIVE_SHA256,
        "members": {name: {"sha256": sha(raw), "bytes": len(raw)}
                    for name, raw in files.items()},
        "catalogueEntries": len(works),
        "nonemptyWorkPaths": len(paths),
        "inventoryCounts": inventory.get("Counts"),
        "productionR376Verified": False,
        "editorialCertification": False,
        "scope": "exact historical metadata only; book payloads not extracted",
    }
    # Keep temporary writes on the destination filesystem. No overwrite of
    # an existing index or corpus; remove only our own temporary directory.
    with tempfile.TemporaryDirectory(prefix=".pgk-r260-index-", dir=output.parent) as tmp:
        stage = Path(tmp) / "recovered"
        stage.mkdir()
        for name, raw in files.items():
            dest = stage / name
            dest.parent.mkdir(parents=True, exist_ok=True)
            dest.write_bytes(raw)
            require(sha(dest.read_bytes()) == PINS[name], "Output hash mismatch")
        (stage / "recovery-evidence.json").write_text(
            json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        # Reserve a new output directory atomically, never replace an existing
        # directory. Copy only fixed, validated members from the private stage.
        output.mkdir(exist_ok=False)
        for name in [*files, "recovery-evidence.json"]:
            dest = output / name
            dest.parent.mkdir(parents=True, exist_ok=True)
            with dest.open("xb") as writer:
                writer.write((stage / name).read_bytes())
            if name in PINS:
                require(sha(dest.read_bytes()) == PINS[name], "Final readback mismatch")
    return report


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("archive", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    print(json.dumps(recover(args.archive, args.output), ensure_ascii=False, indent=2))
