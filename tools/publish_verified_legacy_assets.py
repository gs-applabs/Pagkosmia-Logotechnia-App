"""Transfer reviewed PGK archives from existing staging to public Releases.

No private download, automatic approval, overwrite, Git mirror, execution of
archived binaries, security bypass, or deletion. Python 3.12+ and authenticated gh.
"""
import argparse
import hashlib
import json
from pathlib import Path, PurePosixPath
import shutil
import stat
import subprocess
import tempfile
import urllib.parse
import urllib.request
import zipfile

REPO = "gs-applabs/Pagkosmia-Logotechnia-App"
SOURCE_ID = 1473506651
DEST_ID = 1476362580
EXCLUDED = {"799002160", "799002193", "797088755"}
BASES = {"public-domain", "original-authored", "licensed-for-redistribution"}
INVENTORY = "data/migration/public-storage-closure-20261222.json"
PIN = "7e0cbf6dd19396caaa86f17cc0722e9c2d74ecfc"

def require(ok, message):
    if not ok:
        raise ValueError(message)

def gh(*args):
    return subprocess.check_output(["gh", *args], text=True, encoding="utf-8").strip()

def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))

def digest(path):
    with path.open("rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()

def write_new(path, data):
    with path.open("x", encoding="utf-8") as f:
        json.dump(data, f, ensure_ascii=False, indent=2)
        f.write("\n")

def exact(path, row):
    require(path.is_file() and not path.is_symlink(), "Missing or linked asset: "+row["name"])
    require(path.stat().st_size == row["bytes"] and digest(path) == row["sha256"],
            "Size/hash mismatch: "+row["name"])

def archive_members(path, name):
    if not name.lower().endswith(".zip"):
        return {}
    result = {}
    with zipfile.ZipFile(path) as z:
        for i in z.infolist():
            if i.is_dir():
                continue
            p = PurePosixPath(i.filename)
            require(not p.is_absolute() and ".." not in p.parts and "\\" not in i.filename
                    and ":" not in i.filename and not stat.S_ISLNK(i.external_attr >> 16),
                    "Unsafe ZIP member: "+i.filename)
            require(i.filename not in result, "Duplicate ZIP member")
            with z.open(i) as f:
                result[i.filename] = hashlib.file_digest(f, "sha256").hexdigest()
    return result

def load_plan(workspace, inventory, seed=None):
    report = read(workspace/"PGK-backup-partial-report.json")
    require(report["source_id"] == SOURCE_ID and report["retained_public_id"] == DEST_ID,
            "Wrong source/destination report")
    require(report["git_restore_verified"] and report["manifest_verified"]
            and report["lfs_payloads_verified"] and not report["release_assets_failed"],
            "Backup verification incomplete")
    require(inventory["sourceId"] == SOURCE_ID and inventory["destinationId"] == DEST_ID,
            "Wrong public inventory")
    byid = {str(a["id"]): a for a in report["assets_verified"]}
    blocked = {str(a["id"]) for a in report["release_assets_blocked"]}
    require(len(byid) == 42 and len(report["assets_verified"]) == 42 and blocked == EXCLUDED,
            "Expected exact 42 verified + 3 excluded assets")
    require({a["id"] for a in inventory["assets"] if a["id"] not in EXCLUDED} == set(byid),
            "Public and local asset IDs differ")
    plan = []
    for row in inventory["assets"]:
        if row["id"] in EXCLUDED:
            continue
        item = byid[row["id"]]
        require(all(item[k] == row[k] for k in ("name", "bytes", "sha256"))
                and item["tag"] == row["sourceTag"], "Inventory mismatch: "+row["id"])
        path = (workspace/item["path"]).resolve()
        require(path.is_relative_to(workspace.resolve()), "Asset outside staging")
        exact(path, row)
        plan.append((row, path))
    if seed is not None:
        row = dict(inventory["seed"])
        row["bytes"] = seed.stat().st_size
        exact(seed, row)
        plan.append((row, seed.resolve()))
    return plan

def draft(plan):
    return {"schema":1, "purpose":"public-distribution", "approvedBy":None,
            "assets":{r["id"]:{"name":r["name"],"sha256":r["sha256"],"basis":None,
                "evidence":"","privacyReviewed":False,"securityReviewed":False,
                "members":{p:{"sha256":s,"basis":None,"evidence":""}
                    for p,s in archive_members(f,r["name"]).items()}}
                for r,f in plan}}

def approved(row, path, review):
    a = review.get("assets", {}).get(row["id"], {})
    if not (review.get("schema")==1 and review.get("purpose")=="public-distribution"
            and isinstance(review.get("approvedBy"),str) and review["approvedBy"].strip()
            and a.get("name")==row["name"] and a.get("sha256")==row["sha256"]
            and a.get("basis") in BASES and isinstance(a.get("evidence"),str) and a["evidence"].strip()
            and a.get("privacyReviewed") is True and a.get("securityReviewed") is True):
        return False
    members = archive_members(path,row["name"])
    ledger = a.get("members",{})
    return set(ledger)==set(members) and all(
        ledger[p].get("sha256")==s and ledger[p].get("basis") in BASES
        and isinstance(ledger[p].get("evidence"),str) and ledger[p]["evidence"].strip()
        for p,s in members.items())

def public_url(tag, name):
    return "https://github.com/"+REPO+"/releases/download/"+urllib.parse.quote(tag,safe="")+"/"+urllib.parse.quote(name,safe="")

def public_readback(row):
    # No gh token, cookies, or private repository credentials.
    request=urllib.request.Request(public_url(row["publicTag"],row["name"]),
                                   headers={"User-Agent":"PGK-public-readback/1.0"})
    with urllib.request.urlopen(request,timeout=120) as response:
        h=hashlib.sha256()
        size=0
        while chunk := response.read(1024*1024):
            h.update(chunk)
            size+=len(chunk)
            require(size<=row["bytes"], "Public asset exceeds expected size")
    require(size==row["bytes"] and h.hexdigest()==row["sha256"],
            "Public readback mismatch: "+row["name"])

def release_list():
    raw=gh("api","--paginate","--slurp","repos/"+REPO+"/releases?per_page=100")
    return [r for page in json.loads(raw) for r in page]

def release_assets(release_id):
    return [a for page in json.loads(gh("api","--paginate","--slurp",
                f"repos/{REPO}/releases/{release_id}/assets?per_page=100")) for a in page]

def transfer(plan, review):
    require(gh("api","user","--jq",".login")=="gs-applabs","Wrong active GitHub account")
    dst=json.loads(gh("api","repos/"+REPO))
    require(dst["id"]==DEST_ID and dst["private"] is False,"Wrong public destination")
    groups={}
    for row,path in plan:
        groups.setdefault(row["publicTag"],[]).append((row,path))
    verified=[]
    held=[]
    for tag,group in groups.items():
        if not all(approved(r,p,review) for r,p in group):
            held.extend(r["id"] for r,p in group)
            print("REVIEW REQUIRED:",tag,flush=True)
            continue
        # The archival tag intentionally references current public code, not a
        # claim that an original private tag/commit ancestry was migrated.
        matches=[r for r in release_list() if r["tag_name"]==tag]
        require(len(matches)<=1,"Duplicate release tag")
        if not matches:
            gh("release","create",tag,"--repo",REPO,"--target",PIN,
               "--title","PGK historical archive: "+tag,
               "--notes","Reviewed historical data; not a new application release or editorial certification.",
               "--draft","--prerelease","--latest=false")
            matches=[r for r in release_list() if r["tag_name"]==tag]
        require(len(matches)==1,"Release not uniquely identified")
        rel=matches[0]
        names={r["name"] for r,p in group}
        existing={a["name"]:a for a in release_assets(rel["id"])}
        require(set(existing)<=names,"Unexpected remote asset; manual review required")
        for row,path in group:
            exact(path,row)
            if row["name"] not in existing:
                require(rel["draft"],"Refusing to alter an already public release")
                with tempfile.TemporaryDirectory(prefix="pgk-transfer-") as tmp:
                    dest=Path(tmp)/row["name"]
                    shutil.copyfile(path,dest)
                    exact(dest,row)
                    gh("release","upload",tag,str(dest),"--repo",REPO)
        uploaded={a["name"]:a for a in release_assets(rel["id"])}
        require(set(uploaded)==names,"Remote release inventory mismatch")
        for row,path in group:
            a=uploaded[row["name"]]
            require(a["size"]==row["bytes"] and a.get("digest")=="sha256:"+row["sha256"],
                    "GitHub digest mismatch: "+row["name"])
        if rel["draft"]:
            gh("release","edit",tag,"--repo",REPO,"--draft=false","--prerelease","--latest=false")
        for row,path in group:
            public_readback(row)
            verified.append({"id":row["id"],"name":row["name"],"sha256":row["sha256"],
                             "url":public_url(tag,row["name"])})
            print("PUBLIC SHA256 PASS:",row["name"],flush=True)
    return {"publicVerified":verified,"heldForReview":held,
            "excluded":sorted(EXCLUDED),"deletionPerformed":False}

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--workspace",required=True,type=Path)
    p.add_argument("--inventory",required=True,type=Path)
    p.add_argument("--review",required=True,type=Path)
    p.add_argument("--seed",type=Path)
    p.add_argument("--publish",action="store_true")
    args=p.parse_args()
    plan=load_plan(args.workspace.resolve(),read(args.inventory),args.seed)
    if not args.publish:
        write_new(args.review,draft(plan))
        print("Review draft created; no rights or publication automatically approved.")
    else:
        result=transfer(plan,read(args.review))
        print(json.dumps(result,ensure_ascii=False,indent=2))
        if result["heldForReview"] or args.seed is None:
            print("PUBLIC CLOSURE INCOMPLETE; do not delete the source.")
            raise SystemExit(2)

if __name__=="__main__":
    main()
