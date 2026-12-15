"""Guarded Golden Triangle editorial replay. Only staged R376 books; no certification.

Validates the audited historical proposals and S22 exact recovery patches before
writing. Does not replace canonical metadata, originals, artwork or later text.
"""
import argparse
import hashlib
import json
from pathlib import Path

WORK = "lupin/triangle.json"
ROOT = Path(__file__).resolve().parents[1]
COVERAGE = "data/editorial-certification/triangle-candidates/E003-S56-coverage.json"

def require(ok, message):
    if not ok:
        raise ValueError(message)

def sha(raw):
    return hashlib.sha256(raw).hexdigest()

def text_hash(s):
    require(isinstance(s, str) and s.strip(), "Missing text")
    return sha(s.encode("utf-8"))

def read(path):
    return json.loads(path.read_bytes().decode("utf-8-sig"))

def pinned_json(root, relative, expected):
    path = (root / relative).resolve()
    require(path.is_relative_to(root.resolve()), "Unsafe pinned input")
    raw = path.read_bytes()
    blob = hashlib.sha1(("blob %d\0" % len(raw)).encode() + raw).hexdigest()
    require(blob == expected, "Pinned Git blob mismatch: " + relative)
    return json.loads(raw.decode("utf-8-sig"))

def load_plan(root):
    root = Path(root)
    coverage = read(root / COVERAGE)
    require(coverage["work"] == WORK and coverage["uniqueIds"] == 3580
            and coverage["duplicateIds"] == 0, "Invalid coverage audit")
    noops = set(coverage["priorNoOpCorrections"])
    plan = {}
    historical = 0
    corrected = 0
    for part in coverage["auditParts"]:
        audit = pinned_json(root, part["path"], part["blob"])
        require(not audit["problems"] and audit["reviewed"] == part["rows"], "Unresolved audit")
        for packet in audit["packets"]:
            review = pinned_json(root, packet["path"], packet["blob"])
            require(review["work"] == WORK and review["historicalPacket"] == packet["historyPath"]
                    and review["historicalPacketBlob"] == packet["historyBlob"]
                    and packet["historyPinMatch"], "Historical input mismatch")
            history = pinned_json(root, packet["historyPath"], packet["historyBlob"])
            original = {x["id"]: x for x in history["rows"]}
            evidence = {x["id"]: x for x in packet["rows"]}
            require(len(evidence) == len(packet["rows"]) == len(review["rows"]),
                    "Review audit count mismatch")
            for row in review["rows"]:
                bid = row["id"]
                require(bid not in plan and bid in evidence and bid in original, "Invalid ID: " + bid)
                a, b = evidence[bid], original[bid]
                sh = text_hash(b["fr"])
                old = text_hash(b["el"])
                new = text_hash(row["proposedEl"])
                require(sh == a["sourceSha256"] == row["sourceSha256"] == b["sourceSha256"]
                        and old == a["originalGreekSha256"] == row["historicalGreekSha256"]
                        == b["greekSha256"]
                        and new == a["proposedGreekSha256"], "Historical hash mismatch: " + bid)
                require(a["changed"] == (old != new), "Incorrect audit flag: " + bid)
                require(row["changed"] == (old != new) or
                        (bid in noops and row["changed"] and old == new), "Incorrect review flag: " + bid)
                plan[bid] = (sh, old, new, row["proposedEl"])
                historical += 1
                corrected += int(old != new)
    prior = coverage["priorAudit"]
    audit = pinned_json(root, prior["path"], prior["blob"])
    require(audit["verifiedRows"] == prior["rows"] == 582, "Invalid S22 count")
    for packet in audit["packets"]:
        patch = pinned_json(root, packet["path"], packet["blob"])
        require(patch["work"] == WORK, "Wrong recovery work")
        evidence = {x["id"]: x for x in packet["rows"]}
        require(len(evidence) == len(packet["rows"]) == len(patch["changes"]), "S22 count mismatch")
        for row in patch["changes"]:
            bid = row["id"]
            require(bid not in plan and bid in evidence, "Duplicate S22 ID: " + bid)
            a = evidence[bid]
            g = text_hash(row["el"])
            require(g == a["greekSha256"] and row["source_sha256"] == a["sourceSha256"],
                    "S22 hash mismatch: " + bid)
            plan[bid] = (a["sourceSha256"], g, g, row["el"])
    require(historical == 2998 and corrected == coverage["actualHistoricalProposedChanges"] == 741
            and len(plan) == 3580, "Final plan count mismatch")
    return plan

def apply_book(book, plan, verify_only=False):
    """Check all rows before mutation; preserve every field except approved el."""
    blocks = book["blocks"]
    all_ids = [b["id"] for b in blocks]
    require(len(all_ids) == len(set(all_ids)), "Duplicate canonical IDs")
    source = {b["id"]: b for b in blocks if isinstance(b.get("fr"), str) and b["fr"].strip()}
    require(set(source) == set(plan), "Canonical source ID set differs")
    conflicts = []
    pending = []
    for bid, (sh, old, new, proposed) in plan.items():
        b = source[bid]
        if text_hash(b["fr"]) != sh or not isinstance(b.get("el"), str) or not b["el"].strip():
            conflicts.append(bid)
            continue
        g = text_hash(b["el"])
        if verify_only:
            if g != new:
                conflicts.append(bid)
        elif g == new:
            continue
        elif g == old:
            pending.append((b, proposed))
        else:
            conflicts.append(bid)
    require(not conflicts, "Canonical text differs at %d IDs: %s" % (len(conflicts), ", ".join(conflicts[:20])))
    for b, proposed in pending:
        b["el"] = proposed
    return len(pending)

def run(root, corpus, verify_only=False):
    corpus = Path(corpus)
    require(not (corpus / "CI-FIXTURE.txt").exists(), "Fixture forbidden for editorial replay")
    plan = load_plan(root)
    path = corpus / WORK
    inventory_path = corpus / "wpf-inventory.json"
    raw = path.read_bytes()
    inventory = read(inventory_path)
    require(sha(raw) == inventory["BookHashes"][WORK], "Canonical inventory hash mismatch")
    book = json.loads(raw.decode("utf-8-sig"))
    changed = apply_book(book, plan, verify_only)
    if changed:
        updated = (json.dumps(book, ensure_ascii=False, indent=2) + "\n").encode("utf-8")
        inventory["BookHashes"][WORK] = sha(updated)
        invraw = (json.dumps(inventory, ensure_ascii=False, indent=2) + "\n").encode("utf-8")
        # Only a disposable build stage is writable. Never mutate the pinned archive.
        tmp = path.with_suffix(".json.s56-tmp")
        itmp = inventory_path.with_suffix(".json.s56-tmp")
        require(not tmp.exists() and not itmp.exists(), "Stale staging files")
        tmp.write_bytes(updated)
        itmp.write_bytes(invraw)
        tmp.replace(path)
        itmp.replace(inventory_path)
    checked = read(path)
    apply_book(checked, plan, True)
    final = sha(path.read_bytes())
    require(final == read(inventory_path)["BookHashes"][WORK], "Readback inventory mismatch")
    return {"work": WORK, "verifiedRows": len(plan), "appliedThisRun": changed,
            "bookSha256": final, "canonicalReadbackVerified": True,
            "editorialCertification": False, "distributionCertified": False}

if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("corpus", type=Path)
    p.add_argument("--repo-root", type=Path, default=ROOT)
    p.add_argument("--verify-only", action="store_true")
    p.add_argument("--report", type=Path)
    args = p.parse_args()
    report = run(args.repo_root, args.corpus, args.verify_only)
    print(json.dumps(report, ensure_ascii=False))
    if args.report:
        args.report.parent.mkdir(parents=True, exist_ok=True)
        args.report.write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
