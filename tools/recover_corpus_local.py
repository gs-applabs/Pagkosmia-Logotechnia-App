"""Recover and verify a pinned PGK corpus without GitHub Actions.
With --publish, an authenticated gh and a clean, current Git checkout are required.
No old releases are deleted and no existing release or branch is overwritten.
"""
import argparse
import hashlib
import json
from pathlib import Path
import re
import shutil
import subprocess
import tempfile
import zipfile

from tools.apply_translation_queue import digest, dump, require, safe_name, publish
from tools.consolidate_recovery import reconcile, verify_text_input
from tools.materialize_text_corpus import make_packets, verify_books, write_tree, materialize
from tools.prepare_translation_batch import prepare
from tools.verify_application_corpus import verify
from tools.corpus_coverage import require_target
from tools.archive_editorial_recovery import archive_plan, archive_recovery

ROOT = Path(__file__).resolve().parents[1]
REPO = "gs-applabs/Pagkosmia-Logotechnia"

def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))

def run(*args, cwd=ROOT, capture=False, stdout=None):
    if capture:
        return subprocess.check_output(args,cwd=cwd,text=True,encoding="utf-8").strip()
    subprocess.run(args,cwd=cwd,check=True,stdout=stdout)

def git(*args, cwd=ROOT, capture=False):
    return run("git",*args,cwd=cwd,capture=capture)

def gh(*args, capture=False, stdout=None):
    return run("gh",*args,capture=capture,stdout=stdout)

def sha(path):
    with path.open("rb") as f:
        return hashlib.file_digest(f,"sha256").hexdigest()

def remote_head():
    parts = git("ls-remote","--exit-code","origin","refs/heads/main",capture=True).split()
    require(len(parts)==2 and parts[1]=="refs/heads/main","Unexpected main reference")
    return parts[0]

def check_checkout():
    head=git("rev-parse","HEAD",capture=True)
    require(git("branch","--show-current",capture=True)=="main","Checkout main first")
    require(not git("status","--porcelain",capture=True),"Use a clean checkout")
    url=git("remote","get-url","origin",capture=True)
    allowed={f"https://github.com/{REPO}",f"https://github.com/{REPO}.git",f"git@github.com:{REPO}.git"}
    require(url in allowed,"Unexpected Git origin")
    require(head==remote_head(),"Fetch the latest main before publication")
    info=json.loads(gh("repo","view",REPO,"--json","nameWithOwner,visibility",capture=True))
    require(info["nameWithOwner"].lower()==REPO.lower() and info["visibility"]=="PRIVATE","Private repository check failed")
    return head

def validate_download(path, pinned, text_only):
    if not text_only:
        require(path.stat().st_size==pinned["bytes"] and sha(path)==pinned["sha256"],
                "Full base ZIP size or SHA-256 mismatch")
    with zipfile.ZipFile(path) as archive:
        verify_text_input(archive,pinned)
        if text_only:
            require("TRANSLATIONS-MANIFEST.json" in archive.namelist(),
                    "Expected the text-only release archive")

def fetch_base(pinned, out, text_only=False):
    name=f'PGK-{pinned["corpus"]}-translations.zip' if text_only else pinned["asset"]
    require(Path(name).name==name and name.endswith(".zip"),"Invalid release asset name")
    asset=out/name
    temporary=out/(name+".part")
    require(not asset.exists() and not temporary.exists(),"Download destination already exists")
    try:
        try:
            gh("release","download",pinned["release"],"--repo",REPO,"--pattern",name,"--output",str(temporary))
            validate_download(temporary,pinned,text_only)
        except (subprocess.CalledProcessError,zipfile.BadZipFile,ValueError,OSError) as exc:
            temporary.unlink(missing_ok=True)
            print("Release download failed validation; trying authenticated asset API:",type(exc).__name__,flush=True)
            release=json.loads(gh("api",f"repos/{REPO}/releases/tags/{pinned['release']}",capture=True))
            matches=[a for a in release["assets"] if a["name"]==name]
            require(len(matches)==1,"Release asset not uniquely identified")
            a=matches[0]
            with temporary.open("xb") as stream:
                gh("api","-H","Accept: application/octet-stream",f"repos/{REPO}/releases/assets/{a['id']}",stdout=stream)
            require(temporary.stat().st_size==a["size"],"Release asset size mismatch")
            if a.get("digest"):
                require(a["digest"]=="sha256:"+sha(temporary),"Release asset digest mismatch")
            validate_download(temporary,pinned,text_only)
        temporary.rename(asset)
        return asset
    finally:
        temporary.unlink(missing_ok=True)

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

def release_ids(tag):
    query='.[] | select(.tag_name == '+json.dumps(tag)+') | .id'
    data=gh("api","--paginate",f"repos/{REPO}/releases?per_page=100","--jq",query,capture=True)
    return [int(x) for x in data.splitlines() if x.strip()]

def upload_draft(manifest,manifest_path,head,out):
    rev=manifest["corpus"]
    tag=manifest["release"]
    require(not release_ids(tag),"Target release already exists; inspect it rather than overwrite")
    files=[out/manifest["asset"],out/f"PGK-{rev}-translations.zip",manifest_path]
    gh("release","create",tag,*map(str,files),"--repo",REPO,"--target",head,
       "--title",f"Corpus {rev}","--notes","Verified accumulated Greek translations; editorial certification pending.",
       "--draft","--prerelease","--latest=false")
    ids=release_ids(tag)
    require(len(ids)==1,"Draft release not uniquely identified")
    assets=json.loads(gh("api",f"repos/{REPO}/releases/{ids[0]}/assets",capture=True))
    require({a["name"] for a in assets}=={p.name for p in files},"Draft asset set mismatch")
    check=out/"remote-verified"
    check.mkdir()
    for path in files:
        a=next(x for x in assets if x["name"]==path.name)
        dest=check/path.name
        with dest.open("wb") as stream:
            gh("api","-H","Accept: application/octet-stream",f"repos/{REPO}/releases/assets/{a['id']}",stdout=stream)
        require(dest.stat().st_size==path.stat().st_size and sha(dest)==sha(path),"Remote readback mismatch: "+path.name)
    print("DRAFT RELEASE ASSETS VERIFIED",tag,flush=True)

def publish_snapshot(head,rev,out):
    branch=f"corpus/{rev.lower()}-replayed-{head[:12]}"
    relative=Path("data/corpus")/(rev+"-recovered")
    with tempfile.TemporaryDirectory(prefix="pgk-readable-") as tmp:
        work=Path(tmp)/"work"
        git("worktree","add","--detach",str(work),head)
        try:
            shutil.copytree(out/"readable",work/relative)
            git("add","-f","--",relative.as_posix(),cwd=work)
            git("commit","-m",f"Materialize verified {rev} literary texts",cwd=work)
            sha_commit=git("rev-parse","HEAD",cwd=work,capture=True)
            git("push","origin",f"HEAD:refs/heads/{branch}",cwd=work)
            ref=git("ls-remote","--exit-code","origin",f"refs/heads/{branch}",cwd=work,capture=True)
            require(ref.split()[0]==sha_commit,"Readable branch publication mismatch")
            git("fetch","origin",f"refs/heads/{branch}",cwd=work)
            # Verify that the exact committed snapshot reached the remote.
            require(git("rev-parse","FETCH_HEAD",cwd=work,capture=True)==sha_commit,"Remote readable branch SHA mismatch")
        finally:
            git("worktree","remove","--force",str(work))
    return branch

def pin_release(head,manifest,manifest_path,evidence,q,paths,rev,counts,out,branch):
    require(remote_head()==head,"main moved; do not pin a stale snapshot")
    with tempfile.TemporaryDirectory(prefix="pgk-pin-") as tmp:
        work=Path(tmp)/"work"
        git("worktree","add","--detach",str(work),head)
        try:
            shutil.copyfile(manifest_path,work/"data/consolidated-manifest.json")
            for name in q["patches"]:
                require(re.fullmatch(r"data/translation-patches/R[0-9]+\.json",name),"Invalid queue path")
                git("rm","--",name,cwd=work)
            archive_recovery(work, [path.relative_to(ROOT) for path in paths])
            q.update(baseRevision=rev,workingRevision=rev,patches=[],alignedGreekBlocks=counts["alignedGreekBlocks"])
            q.pop("publishRevision",None)
            (work/"data/translation-queue.json").write_bytes(dump(q))
            t=read(work/"data/application-integration-target.json")
            t.update(pinnedBase=rev,pendingRecoveryBlocks=0,productionCorpusVerification=evidence,
                     readableCorpusBranch=branch,editorialCertification=False)
            t["currentRecoveryEvidence"]["canonicalReplayVerified"]=True
            (work/"data/application-integration-target.json").write_bytes(dump(t))
            with zipfile.ZipFile(out/f"PGK-{rev}-translations.zip") as z:
                packet=prepare(z,manifest,{},rev)
            require(packet["batchBlocks"]==0,"New corpus still has untranslated blocks")
            (work/"data/next-translation-batch.json").write_bytes(dump(packet))
            git("add","--","data/consolidated-manifest.json","data/translation-queue.json",
                "data/application-integration-target.json","data/next-translation-batch.json",cwd=work)
            git("commit","-m",f"Pin verified corpus {rev}; preserve editorial evidence in history",cwd=work)
            require(remote_head()==head,"main moved during verification")
            gh("release","edit",manifest["release"],"--repo",REPO,"--draft=false","--prerelease","--latest=false")
            git("push","origin","HEAD:refs/heads/main",cwd=work)
            require(remote_head()==git("rev-parse","HEAD",cwd=work,capture=True),"Pin commit not confirmed")
        finally:
            git("worktree","remove","--force",str(work))
    print("PUBLISHED AND PINNED",rev,branch,flush=True)

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base",type=Path,help="Existing pinned ZIP; otherwise gh downloads it")
    parser.add_argument("--text-only",action="store_true",help="Recover verified text without artwork or a production release")
    parser.add_argument("--publish-readable",action="store_true",help="Publish only a private readable text branch; requires --text-only")
    parser.add_argument("--output",required=True,type=Path,help="New output directory outside the checkout")
    parser.add_argument("--publish",action="store_true",help="Publish verified release and update main; requires gh and clean clone")
    args=parser.parse_args()
    if args.publish_readable and not args.text_only:
        parser.error("--publish-readable requires --text-only")
    if args.publish and args.text_only:
        parser.error("--publish requires the full corpus; use --publish-readable for text")
    out=args.output.resolve()
    require(not out.is_relative_to(ROOT),"Output must be outside the repository")
    head=check_checkout() if args.publish or args.publish_readable else None
    out.mkdir(parents=True,exist_ok=False)
    pinned=read(ROOT/"data/consolidated-manifest.json")
    target=read(ROOT/"data/application-integration-target.json")
    base=args.base.resolve() if args.base else fetch_base(pinned,out,args.text_only)
    if args.text_only:
        record=materialize(base,out/"readable",root=ROOT,recovery=True)
        require(record["revision"]==target["revision"] and record["recoveryReplayed"],
                "Incomplete readable recovery")
        if args.publish_readable:
            require(remote_head()==head,"main changed while recovering; no publication attempted")
            branch=publish_snapshot(head,record["revision"],out)
            print("PRIVATE READABLE SNAPSHOT",branch,flush=True)
        print("TEXT ONLY; no production release or pinned revision changed",flush=True)
        return
    manifest,mp,evidence,q,paths,rev,counts=recover(base,out,pinned,target)
    if args.publish:
        require(remote_head()==head,"main changed while recovering; no publication attempted")
        archive_plan(ROOT, [path.relative_to(ROOT) for path in paths])
        upload_draft(manifest,mp,head,out)
        branch=publish_snapshot(head,rev,out)
        pin_release(head,manifest,mp,evidence,q,paths,rev,counts,out,branch)
    else:
        print("LOCAL ONLY; no GitHub release or pinned revision changed",flush=True)

if __name__=="__main__":
    main()
