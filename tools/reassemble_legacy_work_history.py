"""Reassemble and verify the exact legacy work-history JSON, without editing a corpus."""
import argparse
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
MANIFEST = ROOT / "history/work-history/consolidated-history-parts/manifest.json"
PIN = "342c3e05d07cb46ee651e9ab8f9ae74128804e90"

def blob_id(raw):
    return hashlib.sha1(f"blob {len(raw)}".encode("ascii") + bytes([0]) + raw).hexdigest()

def recover(root=ROOT):
    manifest_path = root / MANIFEST.relative_to(ROOT)
    m = json.loads(manifest_path.read_bytes())
    if m["sourceGitBlob"] != PIN or len(m["parts"]) != 37:
        raise ValueError("Unexpected legacy source identity")
    chunks = []
    for i, record in enumerate(m["parts"], 1):
        expected = f"history/work-history/consolidated-history-parts/part-{i:03}.txt"
        if record["path"] != expected:
            raise ValueError("Unexpected part path or order")
        raw = (root / expected).read_bytes()
        if len(raw) != record["bytes"] or blob_id(raw) != record["gitBlob"]:
            raise ValueError(f"Part {i} verification failed")
        chunks.append(raw)
    raw = b"".join(chunks)
    if len(raw) != 6710760 or blob_id(raw) != PIN:
        raise ValueError("Reconstructed source mismatch")
    data = json.loads(raw)
    if len(data["editorial"]["changes"]) != 608 or len(data["inventory"]) != 117:
        raise ValueError("Unexpected historical scope")
    return raw

def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--output", type=Path)
    a = p.parse_args()
    raw = recover()
    if a.output:
        with a.output.open("xb") as f:
            f.write(raw)
    print(json.dumps({"bytes": len(raw), "gitBlob": blob_id(raw), "editorialChanges": 608, "inventoryEntries": 117, "canonicalApplied": False}))

if __name__ == "__main__":
    main()
