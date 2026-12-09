"""Materialize every pinned literary text into ordinary private Git files.
No artwork, derived exports, synthetic replacements, or editorial certification.
The pinned base is written before any recovery replay is attempted.
"""
import argparse
import hashlib
import json
import re
from pathlib import Path
import zipfile

from tools.apply_translation_queue import digest, dump, require, safe_name
from tools.consolidate_recovery import verify_text_input, reconcile
from tools.corpus_coverage import count_blocks, require_target

ROOT = Path(__file__).resolve().parents[1]

def load(path):
    return json.loads(path.read_text(encoding="utf-8"))

def write_tree(out, files):
    require(not out.exists(), "Refusing to overwrite an existing corpus")
    out.mkdir(parents=True)
    for name, raw in sorted(files.items()):
        p = out / safe_name(name)
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_bytes(raw)
        require(p.read_bytes() == raw, "Readback mismatch: " + name)

def make_packets(raw_files, revision, limit=70000):
    index = json.loads(raw_files["wpf-index.json"])
    packets = {}
    works = []
    visited = set()
    for item in index["Works"]:
        name = item.get("Path")
        if not name:
            continue
        require(name in raw_files and name not in visited, "Invalid work path: " + str(name))
        visited.add(name)
        book = json.loads(raw_files[name])
        rows = book["blocks"]
        ids = [row["id"] for row in rows]
        require(len(set(ids)) == len(ids), "Duplicate canonical IDs: " + name)
        prefix = name.removesuffix(".json")
        meta_path = prefix + "/metadata.json"
        packets[meta_path] = dump({k:v for k,v in book.items() if k != "blocks"})
        entry = {"work":name, "sha256":digest(raw_files[name]), "language":item.get("OriginalLanguage"),
                 "metadata":meta_path, "metadataSha256":digest(packets[meta_path]), "blocks":len(rows), "packets":[]}
        batch = []
        size = 0
        def flush():
            if not batch:
                return
            p = prefix + f"/{len(entry['packets']) + 1:04d}.json"
            raw = dump({"work":name,"revision":revision,"blocks":batch})
            packets[p] = raw
            entry["packets"].append({"path":p,"sha256":digest(raw),"count":len(batch),
                                     "firstId":batch[0]["id"],"lastId":batch[-1]["id"]})
            batch.clear()
        for row in rows:
            n = len(dump(row))
            if batch and size + n > limit:
                flush()
                size = 0
            batch.append(row)
            size += n
        flush()
        rebuilt = [row for p in entry["packets"] for row in json.loads(packets[p["path"]])["blocks"]]
        require(rebuilt == rows, "Packet reconstruction mismatch: " + name)
        works.append(entry)
    packets["index.json"] = dump({"revision":revision,"workCount":len(works),"works":works,
                                  "editorialCertification":False})
    return packets

def verify_books(raw):
    """Independently recount actual text blocks in every indexed book."""
    index = json.loads(raw["wpf-index.json"])["Works"]
    inv = json.loads(raw["wpf-inventory.json"])
    visited = set()
    original = aligned = 0
    for work in index:
        name = work.get("Path")
        if not name:
            require(work["OriginalBlocks"] == work["GreekAligned"] == 0, "Textless work has counts")
            continue
        require(name in raw and name not in visited, "Invalid or duplicate book path")
        visited.add(name)
        require(digest(raw[name]) == inv["BookHashes"][name], "Book hash mismatch: " + name)
        rows = json.loads(raw[name])["blocks"]
        require(len({b["id"] for b in rows}) == len(rows), "Duplicate book IDs: " + name)
        source, greek, total_greek = count_blocks(rows, work["OriginalLanguage"])
        require((source, greek, total_greek) == (work["OriginalBlocks"],work["GreekAligned"],work["GreekBlocks"]),
                "Book coverage mismatch: " + name)
        original += source
        aligned += greek
    require(visited == set(inv["BookHashes"]), "Inventory book set differs from index")
    return {"originalBlocks": original, "alignedGreekBlocks": aligned, "books": len(visited)}


def materialize(base, out, root=ROOT, recovery=False):
    pinned = load(root / "data/consolidated-manifest.json")
    require(re.fullmatch(r"R[0-9]+", pinned["corpus"]), "Invalid pinned revision")
    with base.open("rb") as stream:
        archive_hash = hashlib.file_digest(stream, "sha256").hexdigest()
    with zipfile.ZipFile(base) as archive:
        names = verify_text_input(archive,pinned)
        if set(archive.namelist()) == set(pinned["files"]):
            require(base.stat().st_size == pinned["bytes"] and archive_hash == pinned["sha256"],
                    "Full archive size or SHA-256 mismatch")
        else:
            require("TRANSLATIONS-MANIFEST.json" in archive.namelist(), "Missing text manifest")
        raw = {name:archive.read(safe_name(name)) for name in sorted(names)}
        revision = pinned["corpus"]
        if recovery:
            _, _, _, changed, revision, _, counts = reconcile(archive, root, pinned)
            raw.update(changed)
        else:
            counts = json.loads(raw["wpf-inventory.json"])["Counts"]
        actual = verify_books(raw)
        require((actual["originalBlocks"], actual["alignedGreekBlocks"]) ==
                (counts["originalBlocks"], counts["alignedGreekBlocks"]), "Actual text coverage mismatch")
        if recovery:
            target = load(root / "data/application-integration-target.json")
            require(revision == target["revision"], "Recovered revision differs from target")
            require_target(actual["originalBlocks"], actual["alignedGreekBlocks"], target)
        files = {"raw/"+name:value for name,value in raw.items()}
        packets = make_packets(raw,revision)
        files.update({"packets/"+name:value for name,value in packets.items()})
        report = {"revision":revision,"baseRevision":pinned["corpus"],"archiveSha256":archive_hash,
                  "recoveryReplayed":recovery,"rawTextFiles":len(raw),"packetFiles":len(packets),
                  "counts":counts,"actualBooksChecked":actual["books"],"files":{name:digest(value) for name,value in sorted(files.items())},
                  "editorialCertification":False,"externalDraftAlignment":False}
        files["manifest.json"] = dump(report)
        write_tree(out,files)
        print(json.dumps({k:v for k,v in report.items() if k!="files"},ensure_ascii=False))
        return report

def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--base",required=True,type=Path)
    p.add_argument("--output",required=True,type=Path)
    p.add_argument("--recovery",action="store_true")
    args = p.parse_args()
    materialize(args.base,args.output,recovery=args.recovery)

if __name__ == "__main__":
    main()
