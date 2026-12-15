"""Place SYN01 summaries in an already verified private corpus stage; no publication."""
import argparse
import copy
import hashlib
import json
from pathlib import Path
import re

PIN = "0c34e3b8014dfe4863092b05514b0ee61d333d9d"
GROUPS = {"cases", "classics", "hugo", "lupin", "verne"}
ROOT = Path(__file__).resolve().parents[1]
BUNDLE = ROOT / "data/visual-staging/synopses/SYN01-complete-117.json"

def require(ok, message):
    if not ok:
        raise ValueError(message)

def sha(raw):
    return hashlib.sha256(raw).hexdigest()

def dump(obj):
    return (json.dumps(obj, ensure_ascii=False, indent=2) + "\n").encode("utf-8")

def two(value):
    return isinstance(value, list) and len(value) == 2 and all(isinstance(s, str) and s.strip() for s in value)

def valid_path(name):
    return isinstance(name, str) and re.fullmatch(r"(cases|classics|hugo|lupin|verne)/[a-z0-9-]+\.json", name) is not None

def load_bundle(path, pin=PIN, expected=117):
    raw = path.read_bytes()
    blob = hashlib.sha1(f"blob {len(raw)}\0".encode() + raw).hexdigest()
    require(blob == pin, "Synopsis source blob differs from approved SYN01 pin")
    doc = json.loads(raw)
    rows = doc["rows"]
    require(doc["revision"] == "SYN01" and len(rows) == doc["works"] == expected, "Synopsis inventory mismatch")
    result = {}
    for row in rows:
        name = row["work"]
        require(valid_path(name) and name not in result and two(row["synopsis"]), "Invalid or duplicate synopsis: " + str(name))
        result[name] = row["synopsis"]
    return result

def project(raw, summaries):
    """Pure transformation; preserve literary data and prior valid paired intros; place all exact synopsis candidates separately."""
    index = json.loads(raw["wpf-index.json"])
    inv = json.loads(raw["wpf-inventory.json"])
    entries = [w for w in index["Works"] if w.get("Path")]
    paths = [w["Path"] for w in entries]
    require(len(paths) == len(set(paths)) and set(paths) == set(summaries) == set(inv["BookHashes"]), "Synopsis/index/book inventory differs")
    changed = dict(raw)
    decisions = []
    for work in entries:
        name = work["Path"]
        require(valid_path(name) and two(summaries[name]), "Invalid work " + name)
        before = raw[name]
        require(sha(before) == inv["BookHashes"][name], "Input book hash mismatch: " + name)
        book = json.loads(before)
        old_book, old_index = book.get("intro"), work.get("Intro")
        # Existing complete corpus intros take precedence; preserve them verbatim.
        selected = old_book if two(old_book) else old_index if two(old_index) else summaries[name]
        status = "preserved-existing" if two(old_book) or two(old_index) else "inserted-candidate"
        book["intro"] = selected
        work["Intro"] = selected
        book["synopsis"] = summaries[name]
        work["Synopsis"] = summaries[name]
        if book != json.loads(before):
            changed[name] = dump(book)
        inv["BookHashes"][name] = sha(changed[name])
        decisions.append({"work": name, "status": status, "candidateMatches": selected == summaries[name],
                          "introSha256": sha(dump(selected)), "synopsisSha256": sha(dump(summaries[name])), "beforeBookSha256": sha(before),
                          "afterBookSha256": sha(changed[name]), "previousBookIntro": old_book,
                          "previousIndexIntro": old_index})
    inv["Counts"]["entriesWithTwoIntroParagraphs"] = sum(isinstance(w.get("Intro"), list) and len(w["Intro"]) >= 2 for w in index["Works"])
    changed["wpf-index.json"] = dump(index)
    changed["wpf-inventory.json"] = dump(inv)
    # Reverse only allowed changes, prove that all literary blocks and cover metadata are untouched.
    for d in decisions:
        name = d["work"]
        original, revised = json.loads(raw[name]), json.loads(changed[name])
        for field in ("intro", "synopsis"):
            revised.pop(field, None)
            original.pop(field, None)
        require(original == revised, "Non-synopsis content changed: " + name)
    report = {"revision": "SYN01", "works": len(decisions), "paragraphs": len(decisions)*2,
              "inserted": sum(d["status"] == "inserted-candidate" for d in decisions),
              "preserved": sum(d["status"] == "preserved-existing" for d in decisions),
              "candidateMatches": sum(d["candidateMatches"] for d in decisions),
              "decisions": decisions, "editorialCertification": False, "productionPublished": False}
    verify(changed, summaries, report)
    return changed, report

def verify(raw, summaries, report):
    index = json.loads(raw["wpf-index.json"])
    inv = json.loads(raw["wpf-inventory.json"])
    entries = [w for w in index["Works"] if w.get("Path")]
    decisions = {d["work"]:d for d in report["decisions"]}
    require(len(entries) == len(decisions) == len(summaries) == report["works"] == len(report["decisions"]), "Readback scope mismatch")
    require(set(decisions) == set(summaries) == set(inv["BookHashes"]) == {w["Path"] for w in entries}, "Readback ID mismatch")
    for w in entries:
        name = w["Path"]
        book = json.loads(raw[name])
        d = decisions[name]
        intro = book.get("intro")
        require(two(intro) and intro == w.get("Intro") and sha(dump(intro)) == d["introSha256"], "Intro placement mismatch: " + name)
        synopsis = book.get("synopsis")
        require(two(synopsis) and synopsis == summaries[name] == w.get("Synopsis") and sha(dump(synopsis)) == d["synopsisSha256"], "Exact synopsis placement mismatch: " + name)
        require(sha(raw[name]) == inv["BookHashes"][name] == d["afterBookSha256"], "Book readback hash mismatch: " + name)
        if d["status"] == "inserted-candidate":
            require(intro == summaries[name], "Inserted candidate differs: " + name)
        else:
            require(d["status"] == "preserved-existing" and intro == (d["previousBookIntro"] if two(d["previousBookIntro"]) else d["previousIndexIntro"]), "Existing intro changed: " + name)
    require(inv["Counts"]["entriesWithTwoIntroParagraphs"] == sum(isinstance(w.get("Intro"), list) and len(w["Intro"]) >= 2 for w in index["Works"]), "Synopsis count mismatch")
    return len(entries)

def read_stage(corpus, summaries):
    require(not (corpus / "CI-FIXTURE.txt").exists(), "Real corpus required")
    root = corpus.resolve(strict=True)
    raw = {}
    for name in sorted(set(summaries) | {"wpf-index.json", "wpf-inventory.json"}):
        p = root / name
        require(p.resolve().is_relative_to(root) and not p.is_symlink() and not p.parent.is_symlink(), "Unsafe corpus path")
        raw[name] = p.read_bytes()
    return raw

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("corpus", type=Path)
    parser.add_argument("--bundle", type=Path, default=BUNDLE)
    parser.add_argument("--report", type=Path, required=True)
    parser.add_argument("--verify-only", action="store_true")
    args = parser.parse_args()
    summaries = load_bundle(args.bundle)
    raw = read_stage(args.corpus, summaries)
    if args.verify_only:
        report = json.loads(args.report.read_bytes())
        count = verify(raw, summaries, report)
    else:
        require(not args.report.exists(), "Use a fresh synopsis report path")
        changed, report = project(raw, summaries)
        for name, value in changed.items():
            if raw[name] != value:
                (args.corpus / name).write_bytes(value)
        count = verify(read_stage(args.corpus, summaries), summaries, report)
        args.report.parent.mkdir(parents=True, exist_ok=True)
        args.report.write_bytes(dump(report))
    print(json.dumps({"verifiedSynopsisPlacement": count, "paragraphs":count*2, "editorialCertification":False}))

if __name__ == "__main__":
    main()
