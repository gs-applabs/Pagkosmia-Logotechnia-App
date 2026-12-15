"""Replay the S89 materialized Greek text into a verified, disposable R376 corpus.
Never infer canonical French matches or modify original text. Fail closed on drift.
"""
import argparse
import hashlib
import json
from pathlib import Path
import copy
import re

ROOT = Path(__file__).resolve().parents[1]
WORK = "lupin/sholmes.json"
MANIFEST = "data/corpus-recovery/R376/lupin/sholmes/S89-manifest.json"

def require(condition, message):
    if not condition:
        raise ValueError(message)

def sha(raw):
    return hashlib.sha256(raw).hexdigest()

def text_hash(value):
    require(isinstance(value, str) and value.strip(), "Missing text")
    return sha(value.encode("utf-8"))

def read(path):
    return json.loads(path.read_bytes().decode("utf-8-sig"))

def dump(obj):
    return (json.dumps(obj, ensure_ascii=False, indent=2) + "\n").encode("utf-8")

def load_plan(root):
    manifest = read(root / MANIFEST)
    require(manifest["work"] == WORK and manifest["session"] == 89, "Wrong manifest")
    plan = {}
    prefix = Path(MANIFEST).parent
    for entry in manifest["packets"]:
        relative = Path(entry["path"])
        require(relative.parent == prefix and re.fullmatch(r"S89[A-C]-corrected-text-[0-9]+\.json", relative.name), "Unsafe packet")
        raw = (root / relative).read_bytes()
        require(sha(raw) == entry["sha256"], "Packet hash mismatch")
        packet = json.loads(raw)
        require(packet["work"] == WORK and packet["session"] == 89, "Wrong packet")
        require(len(packet["blocks"]) == entry["rows"] == packet["rows"], "Packet count")
        for row in packet["blocks"]:
            bid = row["id"]
            require(bid not in plan and text_hash(row["el"]) == row["greekSha256"], "Duplicate or invalid Greek: " + bid)
            if "sourceSha256" in row:
                require(text_hash(row["fr"]) == row["sourceSha256"], "Historical French mismatch: " + bid)
            plan[bid] = row
        require(sum(r["beforeGreekSha256"] != r["greekSha256"] for r in packet["blocks"]) == entry["correctedRows"], "Packet correction count")
    require(len(plan) == manifest["totalRows"] == 2958, "Incomplete plan")
    require(sum(r["beforeGreekSha256"] != r["greekSha256"] for r in plan.values()) == manifest["correctedRows"] == 517, "Correction total")
    require(sum("sourceSha256" in r for r in plan.values()) == 432, "Historical source count")
    return plan, manifest["sourceRanges"]

def apply_book(book, plan, ranges, verify_only=False):
    """Preflight every ID, canonical French range and Greek before/after hash."""
    blocks = book["blocks"]
    require(len({b["id"] for b in blocks}) == len(blocks), "Duplicate canonical IDs")
    source = {b["id"]: b for b in blocks if isinstance(b.get("fr"), str) and b["fr"].strip()}
    require(set(source) == set(plan), "Canonical source ID set differs")
    groups = {}
    pending = []
    for bid, block in source.items():
        row = plan[bid]
        fhash = text_hash(block["fr"])
        if "sourceSha256" in row:
            require(fhash == row["sourceSha256"], "Canonical French mismatch: " + bid)
        else:
            groups.setdefault(row["revision"], []).append((bid, fhash))
        current = text_hash(block.get("el"))
        if current == row["greekSha256"]:
            continue
        require(not verify_only and current == row["beforeGreekSha256"], "Canonical Greek mismatch: " + bid)
        pending.append((block, row["el"]))
    require(len(ranges) == len(groups) and set(groups) == {r["revision"] for r in ranges}, "Source range set mismatch")
    for record in ranges:
        group = groups[record["revision"]]
        require(len(group) == record["rows"] and group[0][0] == record["first"] and group[-1][0] == record["last"], "Source range IDs: " + record["revision"])
        actual = sha("\n".join(bid + ":" + h for bid, h in group).encode("utf-8"))
        require(actual == record["sourceRangeSha256"], "Canonical French range mismatch: " + record["revision"])
    before = copy.deepcopy(book)
    for block, proposed in pending:
        block["el"] = proposed
    check = copy.deepcopy(book)
    for old, new in zip(before["blocks"], check["blocks"], strict=True):
        if old["id"] in plan:
            new["el"] = old["el"]
    require(check == before, "Non-Greek content changed")
    return len(pending)

def run(root, corpus, verify_only=False):
    require(not (corpus / "CI-FIXTURE.txt").exists(), "Fixture forbidden")
    plan, ranges = load_plan(root)
    path, invpath = corpus / WORK, corpus / "wpf-inventory.json"
    raw, inv = path.read_bytes(), read(invpath)
    require(sha(raw) == inv["BookHashes"][WORK], "Input book inventory mismatch")
    book = json.loads(raw.decode("utf-8-sig"))
    changed = apply_book(book, plan, ranges, verify_only)
    if changed:
        updated = dump(book)
        inv["BookHashes"][WORK] = sha(updated)
        tmp = path.with_suffix(".json.s89-tmp")
        itmp = invpath.with_suffix(".json.s89-tmp")
        require(not tmp.exists() and not itmp.exists(), "Stale temporary files")
        tmp.write_bytes(updated)
        itmp.write_bytes(dump(inv))
        tmp.replace(path)
        itmp.replace(invpath)
    apply_book(read(path), plan, ranges, True)
    final = sha(path.read_bytes())
    require(final == read(invpath)["BookHashes"][WORK], "Readback inventory mismatch")
    return {"work": WORK, "verifiedRows": len(plan), "appliedThisRun": changed,
            "canonicalFrenchRangeVerified": True, "bookSha256": final,
            "productionPublished": False, "publisherCertificationRequired": False}

if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("corpus", type=Path)
    p.add_argument("--repo-root", type=Path, default=ROOT)
    p.add_argument("--verify-only", action="store_true")
    p.add_argument("--report", type=Path)
    a = p.parse_args()
    report = run(a.repo_root, a.corpus, a.verify_only)
    print(json.dumps(report, ensure_ascii=False))
    if a.report:
        a.report.parent.mkdir(parents=True, exist_ok=True)
        a.report.write_bytes(dump(report))
