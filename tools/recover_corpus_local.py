"""Recover a pinned PGK corpus from an explicit local or verified public ZIP.
No private download, remote publication or repository changes are performed.
"""
import argparse
import hashlib
import json
from pathlib import Path
import re
import tempfile
from tools.fetch_public_corpus import fetch as fetch_public
import zipfile

from tools.apply_translation_queue import digest, dump, require, safe_name, publish
from tools.consolidate_recovery import reconcile, verify_text_input
from tools.materialize_text_corpus import make_packets, verify_books, write_tree, materialize
from tools.verify_application_corpus import verify
from tools.corpus_coverage import require_target

ROOT = Path(__file__).resolve().parents[1]
def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))

def sha(path):
    with path.open("rb") as f:
        return hashlib.file_digest(f,"sha256").hexdigest()

def validate_local_base(path, pinned, text_only, text_lock=None):
    require(path.is_file(), "Local pinned ZIP is missing")
    expected = text_lock if text_only else pinned
    require(isinstance(expected,dict) and expected.get("corpus")==pinned["corpus"],
            "No matching archive lock for this corpus")
    require(path.stat().st_size==expected["bytes"] and sha(path)==expected["sha256"],
            "Pinned base ZIP size or SHA-256 mismatch")
    with zipfile.ZipFile(path) as archive:
        verify_text_input(archive,pinned)
        if text_only:
            require("TRANSLATIONS-MANIFEST.json" in archive.namelist(),
                    "Expected the text-only release archive")

def verify_archive(path, manifest, stage):
    require(path.stat().st_size==manifest["bytes"] and sha(path)==manifest["sha256"],"Archive SHA-256 or size mismatch")
    require(not stage.exists(),"Staging path already exists")
    stage.mkdir(parents=True)
    with zipfile.ZipFile(path) as z:
        names=z.namelist()
        require(len(names)==len(set(names)) and set(names)==set(manifest["files"]),"Archive member set mismatch")
        for name,expected in manifest["files"].items():
            safe_name(name)
            dest=stage/name
            require(dest.resolve().is_relative_to(stage.resolve()),"Unsafe archive member")
            raw=z.read(name)
            require(digest(raw)==expected,"Archive member hash mismatch: "+name)
            dest.parent.mkdir(parents=True,exist_ok=True)
            dest.write_bytes(raw)
            require(digest(dest.read_bytes())==expected,"Staged member mismatch: "+name)

def recover(base,out,pinned,target):
    require(base.stat().st_size==pinned["bytes"] and sha(base)==pinned["sha256"],"Wrong full base ZIP")
    with zipfile.ZipFile(base) as z:
        verify_text_input(z,pinned)
        q, paths, recovered, changed, rev, count, counts=reconcile(z,ROOT,pinned)
    require(re.fullmatch(r"R[0-9]+",rev) and rev==target["revision"],"Wrong recovered revision")
    require_target(counts["originalBlocks"],counts["alignedGreekBlocks"],target)
    require(count==target["pendingRecoveryBlocks"] and count>0,"Recovery count mismatch")
    publish(base,pinned,changed,rev,out)
    manifest_path=out/f"consolidated-manifest-{rev.lower()}.json"
    manifest=read(manifest_path)
    stage=out/"verified-data"
    verify_archive(out/manifest["asset"],manifest,stage)
    evidence=verify(ROOT,stage)
    require(evidence["minimumRevision"]==rev and evidence["exactRecoveryBlocksVerified"]==count,"Incomplete production evidence")
    raw={name:(stage/name).read_bytes() for name in manifest["files"] if name.endswith(".json") or name=="license.txt"}
    actual=verify_books(raw)
    require_target(actual["originalBlocks"],actual["alignedGreekBlocks"],target)
    readable={"raw/"+name:value for name,value in raw.items()}
    readable.update({"packets/"+name:value for name,value in make_packets(raw,rev).items()})
    record={"revision":rev,"baseRevision":pinned["corpus"],"archiveSha256":manifest["sha256"],
            "counts":counts,"actualBooksChecked":actual["books"],"recoveryReplayed":True,
            "files":{name:digest(value) for name,value in sorted(readable.items())},
            "editorialCertification":False}
    readable["manifest.json"]=dump(record)
    write_tree(out/"readable",readable)
    (out/"production-verification.json").write_bytes(dump(evidence))
    print("VERIFIED LOCAL CORPUS",rev,counts,flush=True)
    return manifest,manifest_path,evidence,q,paths,rev,counts

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    source=parser.add_mutually_exclusive_group(required=True)
    source.add_argument("--base",type=Path,help="Existing verified local pinned ZIP")
    source.add_argument("--public",action="store_true",help="Fetch exact reviewed base from canonical public Releases")
    parser.add_argument("--text-only",action="store_true",help="Recover text without artwork")
    parser.add_argument("--output",required=True,type=Path,help="New output directory outside the checkout")
    args=parser.parse_args()
    out=args.output.resolve()
    require(not out.is_relative_to(ROOT),"Output must be outside the repository")
    pinned=read(ROOT/"data/consolidated-manifest.json")
    target=read(ROOT/"data/application-integration-target.json")
    text_lock=read(ROOT/"data/r260-translations-lock.json") if args.text_only else None
    def execute(base):
        validate_local_base(base,pinned,args.text_only,text_lock)
        out.mkdir(parents=True,exist_ok=False)
        if args.text_only:
            record=materialize(base,out/"readable",root=ROOT,recovery=True)
            require(record["revision"]==target["revision"] and record["recoveryReplayed"],
                    "Incomplete readable recovery")
            print("TEXT ONLY; no production release or pinned revision changed",flush=True)
            return
        recover(base,out,pinned,target)
        print("LOCAL ONLY; no GitHub release or pinned revision changed",flush=True)
    if args.public:
        with tempfile.TemporaryDirectory(prefix="pgk-public-recovery-") as tmp:
            execute(fetch_public("text" if args.text_only else "full",Path(tmp)))
    else:
        execute(args.base.resolve())

if __name__=="__main__":
    main()
