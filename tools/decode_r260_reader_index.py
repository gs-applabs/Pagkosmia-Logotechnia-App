"""Decode a private R260 metadata transfer using the independent pinned hashes.

Run locally with the authorized private checkout. No network, publication,
production installation, or editorial certification is performed.
"""
import argparse
import base64
import binascii
import json
from pathlib import Path
import tempfile

try:
    from .recover_r260_reader_index import (
        ARCHIVE_BYTES, ARCHIVE_SHA256, MAX_MEMBER_BYTES, PINS, require, sha, strict_json,
    )
except ImportError:
    from recover_r260_reader_index import (
        ARCHIVE_BYTES, ARCHIVE_SHA256, MAX_MEMBER_BYTES, PINS, require, sha, strict_json,
    )

PREFIX = "data/private-migration/r260-reader-index/"
CHUNK = 48000
MAX_MANIFEST = 4 * 1024 * 1024


def read_bounded(path, limit):
    require(not path.is_symlink() and path.is_file(), "Missing or linked transfer file: " + path.name)
    with path.open("rb") as stream:
        raw = stream.read(limit + 1)
    require(len(raw) <= limit, "Transfer file exceeds size limit: " + path.name)
    return raw


def decode(transfer, output):
    transfer = Path(transfer).resolve(strict=True)
    require(transfer.is_dir(), "Expected transfer directory")
    output = Path(output).absolute()
    require(not output.exists() and not output.is_symlink(), "Output must be new")
    require(output.parent.is_dir(), "Output parent must exist")
    manifest = strict_json(read_bounded(transfer / "transfer-manifest.json", MAX_MANIFEST))
    require(manifest.get("schema") == "pgk-r260-reader-index-transfer-v1", "Unexpected transfer schema")
    require(manifest.get("revision") == "R260", "Unexpected revision")
    require(manifest.get("archiveSha256") == ARCHIVE_SHA256 and
            manifest.get("archiveBytes") == ARCHIVE_BYTES, "Wrong archive identity")
    members = manifest["members"]
    require(isinstance(members, dict) and set(members) == set(PINS), "Member set mismatch")
    raw_members = {}
    seen = set()
    for name, pin in PINS.items():
        record = members[name]
        count = record["bytes"]
        require(type(count) is int and 0 < count <= MAX_MEMBER_BYTES, "Invalid decoded size")
        require(record.get("sha256") == pin, "Unexpected member pin: " + name)
        encoded_count = ((count + 2) // 3) * 4
        expected_parts = (encoded_count + CHUNK - 1) // CHUNK
        parts = record["parts"]
        require(isinstance(parts, list) and len(parts) == expected_parts, "Wrong part count")
        encoded = bytearray()
        for i, part in enumerate(parts, 1):
            filename = name.replace("/", "--") + ".part" + str(i).zfill(4) + ".b64"
            require(part.get("path") == PREFIX + filename and filename not in seen,
                    "Unexpected, duplicate or out-of-order part")
            seen.add(filename)
            expected_size = min(CHUNK, encoded_count - len(encoded))
            chunk = read_bounded(transfer / filename, CHUNK)
            require(type(part.get("chars")) is int and part["chars"] == expected_size == len(chunk),
                    "Part size mismatch")
            require(sha(chunk) == part.get("sha256"), "Part SHA-256 mismatch")
            encoded.extend(chunk)
        require(len(encoded) == encoded_count, "Encoded size mismatch")
        try:
            raw = base64.b64decode(encoded, validate=True)
        except binascii.Error as exc:
            raise ValueError("Invalid Base64 for " + name) from exc
        require(len(raw) == count and sha(raw) == pin, "Original member hash mismatch: " + name)
        strict_json(raw)
        raw_members[name] = raw
    index = strict_json(raw_members["wpf-index.json"])
    inventory = strict_json(raw_members["wpf-inventory.json"])
    works = index["Works"]
    require(isinstance(works, list) and all(isinstance(w, dict) for w in works), "Invalid works")
    ids = [w.get("Id") for w in works]
    paths = [w.get("Path") for w in works if w.get("Path")]
    require(all(isinstance(x, str) and x.strip() for x in ids), "Blank work ID")
    require(len(ids) == len(set(ids)) and len(paths) == len(set(paths)), "Duplicate work ID/path")
    require(len(works) == manifest.get("catalogueEntries") and
            len(paths) == manifest.get("nonemptyWorkPaths"), "Transfer counts mismatch")
    report = {
        "schema": "pgk-r260-reader-index-decoded-v1",
        "revision": "R260",
        "archiveSha256Reference": ARCHIVE_SHA256,
        "archiveRehashedLocally": False,
        "catalogueEntries": len(works),
        "nonemptyWorkPaths": len(paths),
        "inventoryCounts": inventory.get("Counts"),
        "members": {n: {"sha256": sha(raw), "bytes": len(raw)}
                    for n, raw in raw_members.items()},
        "productionR376Verified": False,
        "editorialCertification": False,
    }
    # All bytes must pass independent pins before creating any final output.
    with tempfile.TemporaryDirectory(prefix=".pgk-r260-decode-", dir=output.parent) as tmp:
        stage = Path(tmp)
        for name, raw in raw_members.items():
            dest = stage / name
            dest.parent.mkdir(parents=True, exist_ok=True)
            dest.write_bytes(raw)
            require(sha(dest.read_bytes()) == PINS[name], "Staging readback mismatch")
        (stage / "recovery-evidence.json").write_text(
            json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        output.mkdir(exist_ok=False)
        for name in [*raw_members, "recovery-evidence.json"]:
            dest = output / name
            dest.parent.mkdir(parents=True, exist_ok=True)
            with dest.open("xb") as writer:
                writer.write((stage / name).read_bytes())
            if name in PINS:
                require(sha(dest.read_bytes()) == PINS[name], "Output readback mismatch")
    return report


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("transfer", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    print(json.dumps(decode(args.transfer, args.output), ensure_ascii=False, indent=2))
