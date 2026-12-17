"""Require exact, reviewed rights evidence for every byte-bearing corpus file.

This verifies the approval ledger, not the underlying legal conclusion.
No network access or automatic approval is performed.
"""
import argparse
import hashlib
import json
from pathlib import Path
import unicodedata

try:
    from .recover_r260_reader_index import strict_json
except ImportError:
    from recover_r260_reader_index import strict_json

BASES = {"public-domain", "original-authored", "licensed-for-redistribution"}
def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()

def inventory(root):
    root = root.resolve(strict=True)
    result = {}
    portable_names = set()
    for p in sorted(root.rglob("*")):
        if p.is_symlink() or p.is_junction():
            raise ValueError("Linked content not distributable")
        if p.is_file():
            if not p.resolve().is_relative_to(root):
                raise ValueError("Content outside corpus")
            name = p.relative_to(root).as_posix()
            if name.casefold() == "ci-fixture.txt":
                raise ValueError("Synthetic library cannot be distributed")
            # Refuse path identities that would collide on a typical Windows
            # installation, even when inventory is generated on Linux.
            key = unicodedata.normalize("NFC", name).casefold()
            if key in portable_names or any(part != part.rstrip(" .") or ":" in part or "\\" in part for part in name.split("/")):
                raise ValueError("Ambiguous distribution path: " + name)
            portable_names.add(key)
            result[name] = digest(p)
    if not result or "wpf-index.json" not in result:
        raise ValueError("Missing corpus")
    return result

def verify(root, ledger):
    actual = inventory(root)
    if (not isinstance(ledger, dict) or type(ledger.get("schema")) is not int or ledger.get("schema") != 1
            or ledger.get("purpose") != "public-distribution"
            or not isinstance(ledger.get("approvedBy"), str) or not ledger["approvedBy"].strip()):
        raise ValueError("Explicit rights approval required")
    files = ledger.get("files")
    if not isinstance(files, dict) or set(files) != set(actual):
        raise ValueError("Rights approval does not cover the exact corpus inventory")
    for name, sha in actual.items():
        row = files[name]
        if not isinstance(row, dict) or row.get("sha256") != sha or row.get("basis") not in BASES or not isinstance(row.get("evidence"), str) or not row["evidence"].strip():
            raise ValueError("Missing or stale rights evidence: " + name)
    return len(actual)

def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("corpus", type=Path)
    p.add_argument("ledger", type=Path)
    p.add_argument("--draft-inventory", action="store_true")
    args = p.parse_args()
    if args.draft_inventory:
        if args.ledger.exists():
            raise ValueError("Refusing to overwrite existing ledger")
        rows = {k: {"sha256": v, "basis": None, "evidence": ""} for k, v in inventory(args.corpus).items()}
        if args.ledger.resolve().is_relative_to(args.corpus.resolve(strict=True)):
            raise ValueError("Keep the ledger outside the corpus")
        with args.ledger.open("x", encoding="utf-8") as stream:
            stream.write(json.dumps({"schema":1,"purpose":"public-distribution","approvedBy":None,"files":rows}, indent=2, ensure_ascii=False)+"\n")
        print("Draft only: no rights approved")
    else:
        count = verify(args.corpus, strict_json(args.ledger.read_bytes()))
        print("PASS exact reviewed distribution ledger:", count, "files; legal conclusion remains the reviewer's responsibility")

if __name__ == "__main__":
    main()
