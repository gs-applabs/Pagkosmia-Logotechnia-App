"""Guarded S70 Barnett editorial overlay. Only a disposable corpus stage is writable.

The exact R260 member and the complete reviewed candidate are pinned independently.
Never overwrite a different Greek revision, change French/source IDs, or certify distribution.
"""
import argparse
import copy
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
WORK = "lupin/barnett.json"
BASE = "data/recovered-history/barnett/R80-book.json"
DIR = "data/editorial-certification/barnett-closure/"
BASE_SHA = "335039b0957181c03d06799431b5a0884d71b7dd341f7adbd325ea91d4d2aa0a"
FINAL_SHA = "1745decfb1f07c5981cceeaff2bb79a54a4efbdf10b0d2d592f02161570e8ddc"
ROW_COUNT = 1766
CHANGED_COUNT = 624


def require(ok, message):
    if not ok:
        raise ValueError(message)


def sha(raw):
    return hashlib.sha256(raw).hexdigest()


def text_hash(s):
    require(isinstance(s, str) and s.strip(), "Missing text")
    return sha(s.encode("utf-8"))


def dump(obj):
    return (json.dumps(obj, ensure_ascii=False, indent=2) + "\n").encode("utf-8")


def load_plan(root):
    root = Path(root)
    base_raw = (root / BASE).read_bytes()
    pinned = json.loads((root / "data/consolidated-manifest.json").read_bytes())
    require(pinned["corpus"] == "R260" and pinned["files"][WORK] == BASE_SHA
            and sha(base_raw) == BASE_SHA, "Barnett exact R260 member mismatch")
    book = json.loads(base_raw)
    ids = [b["id"] for b in book["blocks"]]
    require(len(ids) == len(set(ids)) == ROW_COUNT, "Invalid source ID set")
    blocks = {b["id"]: b for b in book["blocks"]}
    override = json.loads((root / (DIR + "E003-S70-final-overrides.json")).read_bytes())
    require(override["work"] == WORK and override["baseSha256"] == BASE_SHA,
            "Wrong S70 override scope")
    expected = [DIR + "E003-S70-reconciled-%03d.json" % n for n in (1, 2, 3)]
    require([p["path"] for p in override["parts"]] == expected, "Unexpected S70 parts")
    seen, changes = [], {}
    for part in override["parts"]:
        raw = (root / part["path"]).read_bytes()
        blob = hashlib.sha1(("blob %d\0" % len(raw)).encode() + raw).hexdigest()
        require(sha(raw) == part["sha256"] and blob == part["blob"], "S70 part integrity failure")
        packet = json.loads(raw)
        require(packet["work"] == WORK and packet["baseSha256"] == BASE_SHA
                and packet["rangeStart"] == len(seen), "Wrong packet scope")
        part_ids = packet["reviewedIds"]
        require(part_ids == ids[len(seen):len(seen) + len(part_ids)]
                and packet["reviewed"] == len(part_ids)
                and packet["rangeEndExclusive"] == len(seen) + len(part_ids)
                and packet["changed"] == len(packet["patches"]), "Packet coverage failure")
        seen.extend(part_ids)
        for row in packet["patches"]:
            bid = row["id"]
            require(bid in part_ids and bid not in changes, "Invalid patch ID: " + bid)
            b = blocks[bid]
            require(text_hash(b["fr"]) == row["sourceSha256"]
                    and text_hash(b["el"]) == row["baseGreekSha256"]
                    and text_hash(row["proposedEl"]) == row["proposedGreekSha256"]
                    and row["proposedEl"] != b["el"], "Patch integrity failure: " + bid)
            changes[bid] = row["proposedEl"]
    require(seen == ids and len(changes) == 623, "Incomplete S70 review coverage")
    override_ids = set()
    for row in override["overrides"]:
        bid = row["id"]
        require(bid in blocks and bid not in override_ids, "Invalid override ID: " + bid)
        override_ids.add(bid)
        b = blocks[bid]
        require(text_hash(b["fr"]) == row["sourceSha256"]
                and text_hash(changes.get(bid, b["el"])) == row["beforeGreekSha256"]
                and text_hash(row["proposedEl"]) == row["afterGreekSha256"], "Stale override: " + bid)
        changes[bid] = row["proposedEl"]
    require(len(override_ids) == 23, "Unexpected override count")
    staged = copy.deepcopy(book)
    for b in staged["blocks"]:
        if b["id"] in changes:
            b["el"] = changes[b["id"]]
    require(sum(a["el"] != b["el"] for a, b in zip(book["blocks"], staged["blocks"], strict=True))
            == CHANGED_COUNT, "Unexpected final correction count")
    final_raw = (root / (DIR + "barnett.staged.json")).read_bytes()
    require(sha(final_raw) == FINAL_SHA and json.loads(final_raw) == staged, "Staged book differs from replay")
    return base_raw, final_raw, staged


def verify_rows(book, expected):
    actual, reference = book["blocks"], expected["blocks"]
    require(len(actual) == len(reference) == ROW_COUNT, "Book coverage mismatch")
    require(all(a["id"] == b["id"] and a["fr"] == b["fr"] and a["el"] == b["el"]
                for a, b in zip(actual, reference, strict=True)), "Barnett source or Greek mismatch")


def overlay_raw(raw, root, verify_only=False):
    """Pure overlay. Other files and all non-Greek fields remain unchanged."""
    base, final, expected = load_plan(root)
    before = raw[WORK]
    inventory = json.loads(raw["wpf-inventory.json"])
    require(inventory["BookHashes"][WORK] == sha(before), "Canonical inventory hash mismatch")
    out = dict(raw)
    if sha(before) == BASE_SHA and not verify_only:
        require(before == base, "Exact base byte mismatch")
        out[WORK] = final
        inventory["BookHashes"][WORK] = sha(final)
        out["wpf-inventory.json"] = dump(inventory)
        applied = CHANGED_COUNT
    else:
        verify_rows(json.loads(before), expected)
        applied = 0
    verify_rows(json.loads(out[WORK]), expected)
    require(json.loads(out["wpf-inventory.json"])["BookHashes"][WORK] == sha(out[WORK]),
            "Readback inventory mismatch")
    return out, {"work": WORK, "reviewedRows": ROW_COUNT, "finalChangedRows": CHANGED_COUNT,
                 "appliedThisRun": applied, "bookSha256": sha(out[WORK]),
                 "sourceAndGreekVerified": True, "editorialCertification": False,
                 "distributionCertified": False}


def run(root, corpus, verify_only=False):
    corpus = Path(corpus)
    require(not (corpus / "CI-FIXTURE.txt").exists(), "Fixture forbidden for editorial replay")
    paths = {name: corpus / name for name in (WORK, "wpf-inventory.json")}
    before = {name: path.read_bytes() for name, path in paths.items()}
    out, report = overlay_raw(before, root, verify_only)
    if report["appliedThisRun"]:
        tmp = {name: path.with_suffix(".json.s70-tmp") for name, path in paths.items()}
        require(not any(p.exists() for p in tmp.values()), "Stale S70 temporary file")
        replaced = []
        try:
            for name, path in tmp.items():
                path.write_bytes(out[name])
            for name, path in paths.items():
                tmp[name].replace(path)
                replaced.append(name)
        except Exception:
            for name in reversed(replaced):
                tmp[name].write_bytes(before[name])
                tmp[name].replace(paths[name])
            raise
        finally:
            for path in tmp.values():
                path.unlink(missing_ok=True)
    actual = {name: path.read_bytes() for name, path in paths.items()}
    require(actual == out, "S70 disk readback mismatch")
    overlay_raw(actual, root, True)
    report["canonicalReadbackVerified"] = True
    return report


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("corpus", type=Path, help="Disposable staged corpus, never an installed library")
    p.add_argument("--repo-root", type=Path, default=ROOT)
    p.add_argument("--verify-only", action="store_true")
    p.add_argument("--report", type=Path)
    args = p.parse_args()
    report = run(args.repo_root, args.corpus, args.verify_only)
    print(json.dumps(report, ensure_ascii=False))
    if args.report:
        args.report.parent.mkdir(parents=True, exist_ok=True)
        args.report.write_bytes(dump(report))
