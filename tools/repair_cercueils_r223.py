"""One-shot reviewed source repair, R222 -> R223, and chapter V alignment."""
import argparse
import json
from pathlib import Path
import zipfile
from tools.apply_translation_queue import apply, digest, dump, require, publish
from tools.consolidate_recovery import verify_text_input

ROOT = Path(__file__).resolve().parents[1]
NAME = "lupin/cercueils.json"
CAT = "lupin/catalogue.json"
INDEX = "wpf-index.json"
INV = "wpf-inventory.json"

def repair(z, pinned, q, evidence, candidate):
    require(pinned["corpus"] == q["baseRevision"] == q["workingRevision"] == "R222" and not q["patches"], "Expected clean R222")
    require(q["originalBlocks"] == 128943 and q["alignedGreekBlocks"] == 112674, "Unexpected base counts")
    verify_text_input(z, pinned)
    book, cat, index, inv = [json.loads(z.read(n)) for n in (NAME,CAT,INDEX,INV)]
    w = next(w for w in index["Works"] if w["Path"] == NAME)
    cw = next(w for w in cat["works"] if w["id"] == book["id"])
    lang = w["OriginalLanguage"]
    require(lang == "fr" and w["OriginalBlocks"] == 3213 and w["GreekAligned"] == 739, "Unexpected work")
    before = book["blocks"]
    by = {b["id"]:b for b in before}
    require(len(by) == len(before), "Duplicate IDs")
    expected = [f"chapter-05-{i:03d}" for i in range(215,227)] + [f"chapter-06-{i:03d}" for i in range(203,215)]
    records = evidence["duplicateEvidence"]
    require([e["id"] for e in records] == expected, "Unexpected removal list")
    for e in records:
        b, orig = by[e["id"]], by[e["originalId"]]
        require(not (b.get("el") or "").strip() and not b.get("asset") and b.get("kind") != "heading", "Removal would lose content")
        require(digest(b[lang].encode()) == e["source_sha256"] and digest(orig[lang].encode()) == e["originalSourceSha256"], "Source evidence mismatch")
        require(orig[lang].endswith(b[lang]) if e["match"] == "suffix" else orig[lang] == b[lang], "Not a duplicate")
        require(bool((orig.get("el") or "").strip()), "Original translation not preserved")
    book["blocks"] = [b for b in before if b["id"] not in expected]
    require(len(before)-len(book["blocks"]) == 24, "Removal count")
    w["OriginalBlocks"] -= 24
    inv["Counts"]["originalBlocks"] -= 24
    # Stage a virtual, hash-pinned repaired R222 to reuse the ordinary translation validator.
    changes = {NAME:dump(book), CAT:dump(cat), INDEX:dump(index)}
    inv["BookHashes"][NAME] = digest(changes[NAME])
    changes[INV] = dump(inv)
    virtual = dict(pinned, files=dict(pinned["files"], **{n:digest(raw) for n,raw in changes.items()}))
    class Reader:
        def read(self, n):
            return changes[n] if n in changes else z.read(n)
    missing = [b for b in book["blocks"] if (b.get(lang) or "").strip() and not (b.get("el") or "").strip()]
    edits = candidate["changes"]
    require(len(edits) == 203 and [x["id"] for x in edits] == [x["id"] for x in missing[:203]], "Candidate not next contiguous range")
    require(digest("\n".join(b["id"]+":"+digest(b[lang].encode()) for b in missing[:203]).encode()) == candidate["sourceRangeSha256"], "Candidate range mismatch")
    patch = {"revision":"R223","baseRevision":"R222","work":NAME,"changes":edits,
             "progress":{"round":"R223","scope":"chapter-06 through chapter-06-202","translatedSourceBlocks":942,"totalSourceBlocks":3189,"remainingSourceBlocks":2247,"nextUntranslatedId":"chapter-07","newlyTranslatedInR223":203,"notAnEditorialCertification":True},
             "editorialNote":"Διορθώθηκαν 24 παρείσακτες εγγραφές του πρωτοτύπου, με τεκμηρίωση ανεξάρτητης έκδοσης. Ενσωματώθηκε το κεφάλαιο V. Εκκρεμεί τελική φιλολογική επιμέλεια."}
    result, rev, count = apply(Reader(),virtual,[patch],check_expected=False)
    patch["expectedFiles"]={n:digest(raw) for n,raw in result.items()}
    checked, rev2, count2 = apply(Reader(),virtual,[patch])
    require(result == checked and rev == rev2 == "R223" and count == count2 == 203, "Replay mismatch")
    final=json.loads(result[NAME]); final_ids={b["id"] for b in final["blocks"]}
    require(final_ids == set(by)-set(expected), "Unexpected ID change")
    for b in final["blocks"]:
        old=by[b["id"]]
        require({k:v for k,v in old.items() if k!="el"} == {k:v for k,v in b.items() if k!="el"}, "Surviving source changed")
        if (old.get("el") or "").strip():
            require(old["el"]==b["el"], "Existing Greek changed")
    counts=json.loads(result[INV])["Counts"]
    require(counts["originalBlocks"] == 128919 and counts["alignedGreekBlocks"] == 112877, "Final counts")
    return result, counts

def main():
    ap=argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--base",type=Path,required=True)
    ap.add_argument("--output",type=Path,default=Path("translation-output"))
    args=ap.parse_args()
    def load(n): return json.loads((ROOT/n).read_text(encoding="utf-8"))
    pinned,q,evidence,candidate=[load(n) for n in ("data/consolidated-manifest.json","data/translation-queue.json","data/cercueils-source-integrity-r221.json","data/translation-candidates/cercueils-chapter05-aligned.json")]
    with zipfile.ZipFile(args.base) as z:
        result,counts=repair(z,pinned,q,evidence,candidate)
    publish(args.base,pinned,result,"R223",args.output)
    (args.output/"repair-report.json").write_bytes(dump({"revision":"R223","removedDuplicateSourceBlocks":24,"newGreekBlocks":203,"counts":counts,"changedFiles":{n:digest(v) for n,v in result.items()},"editionEvidence":["https://www.fadedpage.com/books/20150512/html.php","https://fr.wikisource.org/wiki/L%E2%80%99%C3%8Ele_aux_trente_cercueils/4","https://fr.wikisource.org/wiki/L%E2%80%99%C3%8Ele_aux_trente_cercueils/5"],"editorialCertification":False}))
    print("PASS R223 source repair and chapter V replay", counts)

if __name__=="__main__":
    main()
