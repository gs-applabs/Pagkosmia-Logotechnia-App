"""Export verified paired text for P001 completion or E002 editorial candidates.
No certification, no edits to the corpus, no image or binary output.
Run inside the private repository against the exact pinned text asset.
"""
import argparse
import json
from pathlib import Path
import re
import zipfile

from tools.consolidate_recovery import reconcile, verify_text_input
from tools.apply_translation_queue import digest, dump, require, safe_name
from tools.corpus_coverage import count_blocks

ROOT = Path(__file__).resolve().parents[1]
PARTIAL = re.compile(r"(?:^|[\s_.-])(opening|excerpt|fragment|abridged|sample|partial|in-progress|incomplete|απόσπασμα|ημιτελές|περίληψη)(?:$|[\s_.-])", re.I)

def has_text(row, lang):
    return isinstance(row.get(lang), str) and bool(row[lang].strip())

def export(base, out, max_bytes, scope='editorial'):
    require(scope in {'editorial', 'completion'}, 'Invalid export scope')
    require(not out.exists(), "Refusing to overwrite an existing editorial snapshot")
    require(max_bytes >= 16000, "Packet size too small")
    pinned = json.loads((ROOT / "data/consolidated-manifest.json").read_text(encoding="utf-8"))
    certification = json.loads((ROOT / "data/transfer-certification-r180-final.json").read_text(encoding="utf-8"))
    if pinned["corpus"] == "R180":
        require(digest(base.read_bytes()) == certification["publishedSha256"]["PGK-R180-translations.zip"], "Pinned archive SHA-256 mismatch")
    sync = json.loads((ROOT / "data/github-translation-sync.json").read_text(encoding="utf-8"))
    policy = sync.get("passPolicy", {})
    if scope == "completion":
        require(policy.get("revision") == "P001" and policy.get("newUntranslatedWorksPaused") is True,
                "Completion export requires the P001 scope")
    audit = policy.get("audit", {})
    integration = {x["work"] for x in audit.get("pendingIntegration", [])}
    greek_only = set(audit.get("greekOnlySourceVerification", []))
    deferred = {x["work"] for x in audit.get("unstartedWithOriginal", [])}
    staged = set(sync.get("externalStaging", {}).get("works", {}))
    if scope == "completion":
        require(not (integration | greek_only | staged) & deferred, "P001 scope overlap")
        require(staged <= integration, "Unregistered staged work")
    with zipfile.ZipFile(base) as archive:
        verify_text_input(archive, pinned)
        _, _, _, changed, rev, _, counts = reconcile(archive, ROOT, pinned)
        def read(name):
            raw = changed.get(name)
            if raw is None:
                raw = archive.read(safe_name(name))
                require(digest(raw) == pinned["files"][name], "Pinned member hash mismatch: " + name)
            return raw, json.loads(raw)
        _, index = read("wpf-index.json")
        inventory = []
        outputs = {}
        visited = set()
        total = aligned = 0
        for work in index["Works"]:
            name = work.get("Path", "")
            entry = {"id": work.get("Id"), "work": name, "title": work.get("Title"),
                     "author": work.get("Author"), "status": work.get("Status"), "certified": False}
            if not name:
                entry["eligibility"] = "catalogue-only"
                inventory.append(entry)
                continue
            require(name not in visited, "Duplicate catalogue work path")
            visited.add(name)
            require(name in pinned["files"] and re.fullmatch(r"[a-zA-Z0-9_-]+/[a-zA-Z0-9_.-]+\.json", name), "Unknown work path: " + name)
            raw, book = read(name)
            lang = work.get("OriginalLanguage")
            rows = book["blocks"]
            ids = [row["id"] for row in rows]
            require(len(ids) == len(set(ids)) and all(isinstance(i, str) and i for i in ids), "Invalid block IDs: " + name)
            source_count, aligned_count, greek_count = count_blocks(rows, lang)
            require((source_count, aligned_count, greek_count) == (work["OriginalBlocks"], work["GreekAligned"], work["GreekBlocks"]), "Coverage mismatch: " + name)
            total += source_count
            aligned += aligned_count
            entry.update(language=lang, originalBlocks=source_count, alignedGreekBlocks=aligned_count,
                         greekBlocks=greek_count, bookSha256=digest(raw))
            markers = " ".join(str(x or "") for x in [name, work.get("Status"), book.get("status"), work.get("Title"), book.get("scope")])
            if not source_count:
                entry["eligibility"] = "missing-original-or-no-source"
            elif lang == 'el':
                entry['eligibility'] = 'greek-original-review-candidate'
                entry['requiresFullEditionConfirmation'] = True
            elif aligned_count != source_count:
                entry["eligibility"] = "unfinished-excluded"
            elif PARTIAL.search(markers):
                entry["eligibility"] = "possible-excerpt-excluded-pending-edition-confirmation"
            else:
                entry["eligibility"] = "full-canonical-coverage-candidate"
                entry["requiresFullEditionConfirmation"] = True
            if scope == "completion":
                if name in deferred:
                    entry["completionEligibility"] = "deferred-unstarted"
                elif name in greek_only or (not source_count and greek_count):
                    entry["completionEligibility"] = "greek-only-source-verification"
                elif name in integration or name in staged:
                    entry["completionEligibility"] = "pending-integration"
                elif 0 < aligned_count < source_count:
                    entry["completionEligibility"] = "other-existing-partial"
                elif not aligned_count and source_count:
                    entry["completionEligibility"] = "deferred-unstarted"
                else:
                    entry["completionEligibility"] = "not-in-completion-scope"
            selected = (entry['eligibility'] in {'full-canonical-coverage-candidate', 'greek-original-review-candidate'} if scope == 'editorial'
                        else entry["completionEligibility"] in {"greek-only-source-verification", "pending-integration", "other-existing-partial"})
            if selected:
                entry["packets"] = []
                prefix = name.removesuffix(".json")
                # Preserve all row fields, headings and notes; metadata is separate.
                metadata = {k:v for k,v in book.items() if k != "blocks"}
                meta_path = prefix + "/metadata.json"
                outputs[meta_path] = dump({"work":name, "bookSha256":digest(raw), "metadata":metadata})
                entry["metadataPath"] = meta_path
                entry["metadataSha256"] = digest(outputs[meta_path])
                batch = []
                def flush():
                    if not batch:
                        return
                    number = len(entry["packets"]) + 1
                    path = prefix + f"/{number:04d}.json"
                    packet = {"work":name, "revision":rev, "language":lang, "bookSha256":digest(raw), "blocks":list(batch)}
                    payload = dump(packet)
                    outputs[path] = payload
                    entry["packets"].append({"path":path,"sha256":digest(payload),"rows":len(batch),"firstId":batch[0]["id"],"lastId":batch[-1]["id"]})
                    batch.clear()
                size = 0
                for row in rows:
                    n = len(dump(row))
                    if batch and size + n > max_bytes:
                        flush()
                        size = 0
                    batch.append(row)
                    size += n
                flush()
                require(sum(p["rows"] for p in entry["packets"]) == len(rows), "Packet count mismatch")
            inventory.append(entry)
        require(total == counts["originalBlocks"] and aligned == counts["alignedGreekBlocks"], "Inventory totals mismatch")
        candidates = [w for w in inventory if w["eligibility"] == "full-canonical-coverage-candidate"]
        selected_works = [w for w in inventory if "packets" in w]
        if scope == "completion":
            require((integration | greek_only) <= {w["work"] for w in selected_works},
                    "P001 required work not exported")
            require(not deferred & {w["work"] for w in selected_works}, "Unstarted work exported")
        report = {"revision":rev,"pinnedRevision":pinned["corpus"],"archiveSha256":digest(base.read_bytes()),
                  "exportScope":scope,
                  "scope":("P001 existing translations and Greek-only verification; no new titles" if scope == "completion"
                           else "completed-book candidates only; canonical coverage is not full-edition or philological certification"),
                  "selectedWorks":len(selected_works),
                  "selectedOriginalBlocks":sum(w["originalBlocks"] for w in selected_works),
                  "selectedGreekBlocks":sum(w["greekBlocks"] for w in selected_works),
                  "counts":{"originalBlocks":total,"alignedGreekBlocks":aligned,"candidateWorks":len(candidates),"candidateAlignedBlocks":sum(w["alignedGreekBlocks"] for w in candidates),"certifiedWorks":0},
                  "works":inventory}
        outputs["index.json"] = dump(report)
        out.mkdir(parents=True, exist_ok=False)
        for name, raw in outputs.items():
            dest = out / safe_name(name)
            dest.parent.mkdir(parents=True, exist_ok=True)
            dest.write_bytes(raw)
            require(digest(dest.read_bytes()) == digest(raw), "Export readback mismatch")
        print(json.dumps({"revision":rev,"scope":scope,"selectedWorks":len(selected_works),"candidateWorks":len(candidates),"files":len(outputs),"certifiedWorks":0}))

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--max-bytes", type=int, default=85000)
    parser.add_argument("--scope", choices=["editorial", "completion"], default="editorial")
    args = parser.parse_args()
    export(args.base, args.output, args.max_bytes, args.scope)

if __name__ == "__main__":
    main()
