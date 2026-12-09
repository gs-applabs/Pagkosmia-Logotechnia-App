"""Fail the real installer build if the committed translation target is not in actual book JSON.
Run against the staged, published and installed corpus. No mutation.
"""
import argparse, hashlib, json
from pathlib import Path
try:
    from .corpus_coverage import count_blocks, require_target
except ImportError:
    from corpus_coverage import count_blocks, require_target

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
    inventory = read(corpus / "wpf-inventory.json")
    inv = inventory["Counts"]
    index = read(corpus / "wpf-index.json")["Works"]
    require(not (corpus / "CI-FIXTURE.txt").exists(), "Fixture is not the real corpus")
    require_target(inv['originalBlocks'], inv['alignedGreekBlocks'], target)
    require(sum(w["GreekAligned"] for w in index) == inv["alignedGreekBlocks"], "Index/inventory mismatch")
    require(sum(w["OriginalBlocks"] for w in index) == inv["originalBlocks"], "Source index mismatch")
    works = {w["Path"]: w for w in index if w["Path"]}
    # Recount all actual books rather than trusting aggregate metadata.
    require(len(works) == sum(bool(w['Path']) for w in index), 'Duplicate work paths')
    actual_original = actual_aligned = 0
    for name, work in works.items():
        raw = (corpus / name).read_bytes()
        require(sha(raw) == inventory['BookHashes'][name], 'Book hash mismatch: ' + name)
        book = json.loads(raw.decode('utf-8-sig'))
        blocks = book['blocks']
        require(len({b['id'] for b in blocks}) == len(blocks), 'Duplicate IDs: ' + name)
        original, aligned, greek = count_blocks(blocks, work['OriginalLanguage'])
        require((original, aligned, greek) == (work['OriginalBlocks'], work['GreekAligned'], work['GreekBlocks']), 'Book coverage mismatch: ' + name)
        actual_original += original
        actual_aligned += aligned
    require((actual_original, actual_aligned) == (inv['originalBlocks'], inv['alignedGreekBlocks']), 'Actual corpus coverage mismatch')
    checked = 0
    seen = set()
    cached_work = None
    blocks = None
    for path in sorted((root / "data/translation-recovery").glob("R*.json"), key=lambda p:int(p.stem[1:])):
        p = read(path)
        work = works[p["work"]]
        if cached_work != p['work']:
            book = read(corpus / p['work'])
            blocks = {b['id']: b for b in book['blocks']}
            cached_work = p['work']
        lang = work["OriginalLanguage"]
        parts = []
        for c in p["changes"]:
            key = p["work"], c["id"]
            require(key not in seen, "Duplicate translation " + str(key))
            seen.add(key)
            b = blocks[c["id"]]
            require(c["el"].strip() and b.get("el") == c["el"], "Greek missing or different " + str(key))
            require(b.get(lang,"").strip(), "Original absent " + str(key))
            source_hash = sha(b[lang].encode('utf-8'))
            require(c.get('source_sha256', source_hash) == source_hash, 'Source block mismatch ' + str(key))
            parts.append(c['id'] + ':' + source_hash)
        require(sha("\n".join(parts).encode("utf-8")) == p["sourceRangeSha256"], "Source range mismatch " + path.name)
        checked += len(parts)
    # Until a new published base includes R198, the entire target chain must be present.
    if int(pinned["corpus"][1:]) < int(target["revision"][1:]):
        require(checked >= target["pendingRecoveryBlocks"], "Missing recovery chain")
    for path, minimum in target["works"].items():
        work = works[path]
        book = read(corpus / path)
        lang = work["OriginalLanguage"]
        _, actual, _ = count_blocks(book['blocks'], lang)
        require(actual == work["GreekAligned"] and actual >= minimum, "Stale book " + path)
    report = {"minimumRevision":target["revision"],"pinnedRevision":pinned["corpus"],"alignedGreekBlocks":inv["alignedGreekBlocks"],"originalBlocks":inv["originalBlocks"],"exactRecoveryBlocksVerified":checked,"actualBooksChecked":len(works),"editorialCertification":False}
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
