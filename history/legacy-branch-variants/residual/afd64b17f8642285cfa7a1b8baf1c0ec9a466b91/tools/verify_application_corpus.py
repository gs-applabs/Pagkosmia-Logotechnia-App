"""Fail the real installer build if the committed translation target is not in actual book JSON.
Run against the staged, published and installed corpus. No mutation.
"""
import argparse, hashlib, json
from pathlib import Path

def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))

def require(ok, message):
    if not ok:
        raise ValueError(message)

def sha(data):
    return hashlib.sha256(data).hexdigest()

def verify(root, corpus):
    target = read(root / "data/application-integration-target.json")
    pinned = read(root / "data/consolidated-manifest.json")
    inv = read(corpus / "wpf-inventory.json")["Counts"]
    index = read(corpus / "wpf-index.json")["Works"]
    require(not (corpus / "CI-FIXTURE.txt").exists(), "Fixture is not the real corpus")
    require(inv["originalBlocks"] == target["originalBlocks"], "Original count changed")
    require(inv["alignedGreekBlocks"] >= target["minimumAlignedGreekBlocks"], "Stale application translation coverage")
    require(sum(w["GreekAligned"] for w in index) == inv["alignedGreekBlocks"], "Index/inventory mismatch")
    require(sum(w["OriginalBlocks"] for w in index) == inv["originalBlocks"], "Source index mismatch")
    works = {w["Path"]: w for w in index if w["Path"]}
    checked = 0
    seen = set()
    for path in sorted((root / "data/translation-recovery").glob("R*.json"), key=lambda p:int(p.stem[1:])):
        p = read(path)
        work = works[p["work"]]
        book = read(corpus / p["work"])
        blocks = {b["id"]: b for b in book["blocks"]}
        require(len(blocks) == len(book["blocks"]), "Duplicate IDs")
        lang = work["OriginalLanguage"]
        parts = []
        for c in p["changes"]:
            key = p["work"], c["id"]
            require(key not in seen, "Duplicate translation " + str(key))
            seen.add(key)
            b = blocks[c["id"]]
            require(c["el"].strip() and b.get("el") == c["el"], "Greek missing or different " + str(key))
            require(b.get(lang,"").strip(), "Original absent " + str(key))
            parts.append(c["id"] + ":" + sha(b[lang].encode("utf-8")))
        require(sha("\n".join(parts).encode("utf-8")) == p["sourceRangeSha256"], "Source range mismatch " + path.name)
        checked += len(parts)
    # Until a new published base includes R198, the entire target chain must be present.
    if int(pinned["corpus"][1:]) < int(target["revision"][1:]):
        require(checked >= target["pendingRecoveryBlocks"], "Missing recovery chain")
    for path, minimum in target["works"].items():
        work = works[path]
        book = read(corpus / path)
        lang = work["OriginalLanguage"]
        actual = sum(bool((b.get(lang) or "").strip()) and bool((b.get("el") or "").strip()) for b in book["blocks"])
        require(actual == work["GreekAligned"] and actual >= minimum, "Stale book " + path)
    report = {"minimumRevision":target["revision"],"pinnedRevision":pinned["corpus"],"alignedGreekBlocks":inv["alignedGreekBlocks"],"originalBlocks":inv["originalBlocks"],"exactRecoveryBlocksVerified":checked,"editorialCertification":False}
    print(json.dumps(report,ensure_ascii=False))
    return report

if __name__ == "__main__":
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("corpus",type=Path)
    ap.add_argument("--repo-root",type=Path,default=Path(__file__).resolve().parents[1])
    ap.add_argument("--report",type=Path)
    args = ap.parse_args()
    result = verify(args.repo_root,args.corpus)
    if args.report:
        args.report.parent.mkdir(parents=True,exist_ok=True)
        args.report.write_text(json.dumps(result,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
