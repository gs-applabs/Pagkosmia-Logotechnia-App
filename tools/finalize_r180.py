"""Pin the locally verified R180 release. Run from the repository root.
Checks all published bytes and source-aligned patches before staging any changes.
Does not push, delete release assets, or delete local ZIPs.
"""
import hashlib
import json
from pathlib import Path
import subprocess
import zipfile

from consolidate_recovery import reconcile
from apply_translation_queue import dump, digest, require

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "translation-output"
EXPECTED = {
    "consolidated-manifest-r180.json": "6915c9a2e3f02dcf5beda19d170a8536c7d0572846a482f534ed96c7b53f579c",
    "PGK-R180-data.zip": "586190475e7d04b781a00e0c1036b4d088041e3b4d11b8c7c202ef63efc39967",
    "PGK-R180-translations.zip": "ffc8fee8b16717f16ef1b73e3264c7a5f331ec46a290c2ac69af26a8dbe505c3",
}
BASE_SHA = "d8d85bd5e7d7b09cb528e3defcc0b9aef6b345170e825108e50b04b7525ccfc2"

def git(*args):
    return subprocess.check_output(["git", *args], cwd=ROOT, text=True).strip()

def load(path):
    return json.loads(path.read_text(encoding="utf-8"))

def file_hash(path):
    with path.open("rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()

def main():
    require(not git("status", "--porcelain", "--untracked-files=no"), "Tracked local changes exist")
    git("fetch", "origin", "main")
    require(git("rev-parse", "HEAD") == git("rev-parse", "origin/main"), "HEAD differs from origin/main")
    require(git("branch", "--show-current") == "main", "Run on main")
    for name, sha in EXPECTED.items():
        require(file_hash(OUT / name) == sha, f"Published asset hash mismatch: {name}")
    old = load(ROOT / "data/consolidated-manifest.json")
    new = load(OUT / "consolidated-manifest-r180.json")
    require(old["corpus"] == "R163" and old["sha256"] == BASE_SHA, "Unexpected pinned base")
    require(new["corpus"] == "R180" and new["release"] == "data-r180", "Unexpected new manifest")
    require(new["asset"] == "PGK-R180-data.zip" and new["sha256"] == EXPECTED[new["asset"]], "New manifest hash mismatch")
    require(set(old["files"]) == set(new["files"]) and len(new["files"]) == 549, "File set mismatch")
    base = ROOT / "PGK-R163-data.zip"
    require(file_hash(base) == BASE_SHA, "Base archive mismatch")
    with zipfile.ZipFile(base) as b:
        q, recovery, normalized, changed, rev, count, counts = reconcile(b, ROOT, old)
        require(rev == "R180" and count == 4253, "Unexpected reconciliation result")
        require(counts["alignedGreekBlocks"] == 105239 and counts["originalBlocks"] == 128943, "Unexpected counts")
        require(len(q["patches"]) == 10 and len(recovery) == 7, "Unexpected patch count")
        expected = {name: digest(changed[name]) if name in changed else sha for name, sha in old["files"].items()}
        require(expected == new["files"], "Manifest differs from independently replayed changes")
        with zipfile.ZipFile(OUT / new["asset"]) as z:
            require(z.testzip() is None and len(z.namelist()) == len(set(z.namelist())) and set(z.namelist()) == set(expected), "Full archive structure mismatch")
            for name, sha in expected.items():
                require(digest(z.read(name)) == sha, f"Full member mismatch: {name}")
            images = [p for p in expected if Path(p).suffix.lower() in {".png",".jpg",".jpeg",".webp",".svg",".gif"}]
            require(len(images) == 279 and all(expected[p] == old["files"][p] for p in images), "Existing artwork changed")
            print("PASS: 549 full members, 279 existing artwork members")
        with zipfile.ZipFile(OUT / "PGK-R180-translations.zip") as z:
            text_expected = {p: s for p,s in expected.items() if p.endswith(".json") or p == "license.txt"}
            tm = json.loads(z.read("TRANSLATIONS-MANIFEST.json"))
            require(tm["revision"] == "R180" and tm["files"] == text_expected, "Text manifest mismatch")
            require(z.testzip() is None and len(z.namelist()) == len(set(z.namelist())) and set(z.namelist()) == set(text_expected) | {"README.md", "TRANSLATIONS-MANIFEST.json"}, "Text archive structure mismatch")
            for name, sha in text_expected.items():
                require(digest(z.read(name)) == sha, f"Text member mismatch: {name}")
            # Generate the next packet using the verified new corpus, before mutating tracked files.
            import sys
            sys.path.insert(0, str(ROOT))
            from tools.prepare_translation_batch import prepare
            packet = prepare(z, new, {}, "R180")
            require(packet["work"] == "lupin/comtesse.json" and packet["blocks"][0]["id"] == "chapter-12-199", "Unexpected next packet")
    applied = list(q["patches"]) + [str(p.relative_to(ROOT).as_posix()) for p in recovery]
    q.update(baseRevision="R180", workingRevision="R180", alignedGreekBlocks=105239, patches=[])
    q.pop("publishRevision", None)
    # All checks above have succeeded; only now update tracked source files.
    (ROOT / "data/consolidated-manifest.json").write_bytes((OUT / "consolidated-manifest-r180.json").read_bytes())
    (ROOT / "data/translation-queue.json").write_bytes(dump(q))
    (ROOT / "data/next-translation-batch.json").write_bytes(dump(packet))
    for name in ("README.md", "docs/BUILD-EL.md"):
        path = ROOT / name
        s = path.read_text(encoding="utf-8")
        s = s.replace("R163", "R180").replace("r163", "r180").replace("100.986", "105.239").replace("100,986", "105,239").replace("103.490", "105.239").replace("103,490", "105,239")
        path.write_text(s, encoding="utf-8")
    cert = {
        "revision": "R180", "baseRevision": "R163",
        "publication": "data-r180", "sourceCommit": git("rev-parse", "HEAD"),
        "publishedSha256": EXPECTED, "fullMembersVerified": 549,
        "existingArtworkPreserved": 279, "newBlocksVerified": 4253,
        "alignedGreekBlocks": 105239, "originalBlocks": 128943,
        "nextWork": packet["work"], "nextUntranslatedId": packet["blocks"][0]["id"],
        "newIndependentArtworkIntegrated": False, "editorialCertification": False,
        "legacyExportsRegenerated": False,
        "appliedPatches": applied,
    }
    cert_path = "data/transfer-certification-r180-final.json"
    (ROOT / cert_path).write_bytes(dump(cert))
    git("rm", "--", *applied)
    git("add", "--", "data/consolidated-manifest.json", "data/translation-queue.json",
        "data/next-translation-batch.json", cert_path, "README.md", "docs/BUILD-EL.md")
    print("CERTIFICATION SUCCESSFUL: R180 verified and staged; no push yet.")
    print("NEXT: chapter-12-199. Existing artwork retained; new artwork and final editorial review pending.")
    print(git("status", "--short"))

if __name__ == "__main__":
    main()
