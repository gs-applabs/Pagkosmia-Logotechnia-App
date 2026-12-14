"""Export only the verified untranslated originals as small Git-tracked packets.

No Greek text is exported or translated here. Use the existing pinned text ZIP
and replay all queued/recovery translations before collecting the missing IDs.
The index and packets are a source snapshot; future patches must still validate
against the pinned corpus. Never modify the corpus or already translated blocks.
"""
import argparse
import hashlib
import json
from pathlib import Path
import re
import sys
import zipfile

from tools.consolidate_recovery import reconcile, verify_text_input
from tools.apply_translation_queue import digest, dump, require

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "data/source-backlog"

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", required=True, type=Path)
    parser.add_argument("--max-chars", type=int, default=60000)
    parser.add_argument("--max-blocks", type=int, default=650)
    args = parser.parse_args()
    require(args.max_chars > 0 and args.max_blocks > 0, "Invalid bounds")
    require(not OUT.exists(), "Source backlog already exists; do not overwrite")
    pinned = json.loads((ROOT / "data/consolidated-manifest.json").read_text(encoding="utf-8"))
    packets = {}
    manifest = {}
    skipped = []
    with zipfile.ZipFile(args.base) as z:
        verify_text_input(z, pinned)
        q, files, recovered, changed, rev, count, counts = reconcile(z, ROOT, pinned)
        def read(name):
            if name in changed:
                return json.loads(changed[name])
            raw = z.read(name)
            require(digest(raw) == pinned["files"][name], f"Hash mismatch: {name}")
            return json.loads(raw)
        index = read("wpf-index.json")
        options = []
        for w in index["Works"]:
            name = w.get("Path", "")
            lang = w.get("OriginalLanguage")
            total, aligned = w.get("OriginalBlocks", 0), w.get("GreekAligned", 0)
            if total <= aligned:
                continue
            status = str(w.get("Status", "")).lower()
            if (not lang or lang == "el" or not name.endswith(".json")
                    or name.count("/") != 1 or name not in pinned["files"]
                    or status in {"blocked", "restricted", "copyright", "unavailable"}):
                skipped.append({"work": name, "remaining": total-aligned, "status": status, "language": lang})
                continue
            options.append((aligned == 0, total-aligned, name, lang, total, aligned))
        require(len({x[2] for x in options}) == len(options), "Duplicate work paths")
        for _, remaining, name, lang, total, aligned in sorted(options):
            require(re.fullmatch(r"[a-zA-Z0-9_-]+/[a-zA-Z0-9_.-]+\.json",name), f"Unsafe work name: {name}")
            b = read(name)
            missing = [row for row in b["blocks"] if (row.get(lang) or "").strip() and not (row.get("el") or "").strip()]
            require(len(missing) == remaining, f"Missing count mismatch: {name}")
            require(len({row["id"] for row in missing}) == remaining, f"Duplicate IDs: {name}")
            start, number = 0, 0
            work_packets = []
            while start < remaining:
                end, chars = start, 0
                while end < remaining:
                    s = missing[end][lang]
                    if end > start and (end-start >= args.max_blocks or chars+len(s)>args.max_chars):
                        break
                    chars += len(s)
                    end += 1
                rows = [{"id":x["id"], "source":x[lang]} for x in missing[start:end]]
                h = digest("\n".join(x["id"]+":"+digest(x["source"].encode("utf-8")) for x in rows).encode("utf-8"))
                number += 1
                path = name.removesuffix(".json") + f"/{number:04d}.json"
                packet = {"snapshotRevision":rev, "work":name, "sourceLanguage":lang,
                          "sourceRangeSha256":h, "translatedSourceBlocksAtStart":aligned+start,
                          "totalSourceBlocks":total, "batchBlocks":len(rows),
                          "nextUntranslatedIdAfterBatch":missing[end]["id"] if end < remaining else None,
                          "blocks":rows}
                raw = dump(packet)
                packets[path] = raw
                work_packets.append({"path":path,"sha256":digest(raw),"rangeSha256":h,"firstId":rows[0]["id"],
                                     "lastId":rows[-1]["id"],"blocks":len(rows)})
                start = end
            manifest[name] = {"language":lang,"translatedAtSnapshot":aligned,"total":total,"remaining":remaining,"packets":work_packets}
        collected = sum(x["remaining"] for x in manifest.values())
        require(collected + sum(x["remaining"] for x in skipped) == counts["originalBlocks"]-counts["alignedGreekBlocks"], "Backlog/inventory mismatch")
        index_data = {"snapshotRevision":rev,"pinnedRevision":pinned["corpus"],
                      "pinnedSha256":pinned["sha256"],"counts":counts,
                      "untranslatedBlocksExported":collected,"packetCount":len(packets),
                      "workCount":len(manifest),"workOrder":list(manifest),"works":manifest,"excluded":skipped}
        # All original and recovery checks are complete before writing any packet.
        OUT.mkdir(parents=True,exist_ok=False)
        for name, raw in packets.items():
            dest=OUT/name
            dest.parent.mkdir(parents=True,exist_ok=True)
            dest.write_bytes(raw)
            require(digest(dest.read_bytes())==digest(raw),f"Write mismatch: {name}")
        (OUT/"index.json").write_bytes(dump(index_data))
        print(f"PASS SOURCE BACKLOG {rev}: {collected} untranslated source blocks, {len(packets)} packets, {len(manifest)} works; {len(skipped)} excluded")
        print("No translated text was written. Review and commit data/source-backlog only.")

if __name__ == "__main__":
    main()
