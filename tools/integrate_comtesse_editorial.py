"""Preflight or apply the S100 Comtesse Greek overlay to a disposable corpus.
No publication; refuse canonical ID, French source, inventory, or Greek baseline drift.
"""
import argparse
import copy
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PLAN = "data/editorial-certification/E003-S100-comtesse-replay-plan.json"
BOOK = "data/corpus-recovery/R376/lupin/comtesse/S100-comtesse-complete.editorial.json"
WORK = "lupin/comtesse.json"

def require(ok, message):
    if not ok:
        raise ValueError(message)

def sha(raw):
    return hashlib.sha256(raw).hexdigest()

def text_hash(s):
    require(isinstance(s, str) and bool(s.strip()), "Missing text")
    return sha(s.encode("utf-8"))

def read(path):
    return json.loads(path.read_bytes().decode("utf-8-sig"))

def dump(value):
    return (json.dumps(value, ensure_ascii=False, indent=2) + "\n").encode("utf-8")

def load_plan(root):
    plan = read(root / PLAN)
    raw = (root / BOOK).read_bytes()
    require(plan["work"] == WORK and plan["bookPath"] == BOOK and sha(raw) == plan["bookSha256"], "Staged book hash mismatch")
    staged = json.loads(raw)
    require(staged["work"] == WORK and len(staged["blocks"]) == len(plan["entries"]) == plan["rows"] == 2767, "Wrong staged book")
    require(len({x["id"] for x in plan["entries"]}) == 2767, "Duplicate planned IDs")
    for row, proposed in zip(plan["entries"], staged["blocks"], strict=True):
        require(row["id"] == proposed["id"] and text_hash(proposed["el"]) == row["greekSha256"], "Staged Greek hash mismatch")
    require(sum(r["beforeGreekSha256"] != r["greekSha256"] for r in plan["entries"]) == plan["changedRows"], "Correction count mismatch")
    require(len(staged["notes"]) == 2, "Missing external footnotes")
    return plan, staged

def preflight(book, plan, staged, verify_only=False):
    source = [b for b in book["blocks"] if isinstance(b.get("fr"), str) and b["fr"].strip()]
    require(len({b["id"] for b in book["blocks"]}) == len(book["blocks"]), "Duplicate canonical IDs")
    require([b["id"] for b in source] == [r["id"] for r in plan["entries"]], "Canonical source ID order mismatch")
    groups = {}
    pending = []
    for block, row, proposed in zip(source, plan["entries"], staged["blocks"], strict=True):
        bid = row["id"]
        fhash = text_hash(block["fr"])
        if "sourceSha256" in row:
            require(fhash == row["sourceSha256"], "Individual French mismatch: " + bid)
        groups.setdefault(row["revision"], []).append(bid + ":" + fhash)
        current = text_hash(block.get("el"))
        if current == row["greekSha256"]:
            continue
        require(not verify_only and current == row["beforeGreekSha256"], "Greek baseline drift: " + bid)
        pending.append((block, proposed["el"]))
    require(set(groups) == {r["revision"] for r in plan["sourceRanges"]}, "Revision set mismatch")
    for r in plan["sourceRanges"]:
        g = groups[r["revision"]]
        require(len(g) == r["rows"] and g[0].split(":")[0] == r["first"] and g[-1].split(":")[0] == r["last"], "Range IDs mismatch")
        require(sha("\n".join(g).encode("utf-8")) == r["sourceRangeSha256"], "French range mismatch: " + r["revision"])
    return pending

def run(root, corpus, apply=False):
    require(not (corpus / "CI-FIXTURE.txt").exists(), "Fixture forbidden")
    plan, staged = load_plan(root)
    path, invpath = corpus / WORK, corpus / "wpf-inventory.json"
    raw, invraw = path.read_bytes(), invpath.read_bytes()
    inv = json.loads(invraw.decode("utf-8-sig"))
    require(sha(raw) == inv["BookHashes"][WORK], "Input inventory mismatch")
    book = json.loads(raw.decode("utf-8-sig"))
    pending = preflight(book, plan, staged)
    count = len(pending)
    if apply and pending:
        before = copy.deepcopy(book)
        for block, el in pending:
            block["el"] = el
        check = copy.deepcopy(book)
        for previous, current in zip(before["blocks"], check["blocks"], strict=True):
            if previous.get("fr"):
                current["el"] = previous.get("el")
        require(check == before, "Non-Greek content changed")
        preflight(book, plan, staged, verify_only=True)
        updated = dump(book)
        inv["BookHashes"][WORK] = sha(updated)
        tmp = path.with_suffix(".json.s100-tmp")
        itmp = invpath.with_suffix(".json.s100-tmp")
        require(not tmp.exists() and not itmp.exists(), "Stale temporary files")
        require(path.read_bytes() == raw and invpath.read_bytes() == invraw, "Concurrent corpus change")
        tmp.write_bytes(updated)
        itmp.write_bytes(dump(inv))
        try:
            tmp.replace(path)
            itmp.replace(invpath)
            preflight(read(path), plan, staged, verify_only=True)
            require(sha(path.read_bytes()) == read(invpath)["BookHashes"][WORK], "Readback inventory mismatch")
        except Exception:
            path.write_bytes(raw)
            invpath.write_bytes(invraw)
            raise
        finally:
            tmp.unlink(missing_ok=True)
            itmp.unlink(missing_ok=True)
    return {"work": WORK, "verifiedRows": 2767, "pendingBeforeApply": count,
            "appliedThisRun": count if apply else 0, "canonicalFrenchRangeVerified": True,
            "bookSha256": sha(path.read_bytes()), "productionPublished": False,
            "externalNotesIntegrated": False, "publisherCertificationRequired": False}

if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("corpus", type=Path, help="Verified disposable corpus directory")
    p.add_argument("--repo-root", type=Path, default=ROOT)
    p.add_argument("--apply", action="store_true", help="Apply only after successful full preflight")
    a = p.parse_args()
    print(json.dumps(run(a.repo_root, a.corpus, a.apply), ensure_ascii=False))
