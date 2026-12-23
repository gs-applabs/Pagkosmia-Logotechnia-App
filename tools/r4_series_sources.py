#!/usr/bin/env python3
"""R4 review source inventory. Read exact R260 archive or existing local copy.
No network, no runtime changes, no automatic crop or portrait identification.
Use actual old covers and credit metadata as evidence; extract only safe pinned
members and produce static contact sheets, grouped by the current author catalog.
"""
import argparse, hashlib, io, json, math, zipfile
from pathlib import Path, PurePosixPath
from PIL import Image, ImageDraw, ImageFont, ImageOps

ROOT=Path(__file__).resolve().parents[1]
PLAN=ROOT/"data/visual-staging/r4-series/plan.json"
MANIFEST=ROOT/"data/consolidated-manifest.json"
MAX_IMAGE_BYTES=16*1024*1024
MAX_PIXELS=24_000_000

def sha(raw):
    return hashlib.sha256(raw).hexdigest()

def require(ok,msg):
    if not ok: raise ValueError(msg)

def git_blob(raw):
    return hashlib.sha1(("blob %d\0"%len(raw)).encode()+raw).hexdigest()

def read_pinned(z,pins,name):
    rel=PurePosixPath(name)
    require(not rel.is_absolute() and ".." not in rel.parts and "\\" not in name and ":" not in name,"unsafe member")
    require(name in pins,"not pinned: "+name)
    info=z.getinfo(name)
    require(not info.is_dir() and info.file_size<=MAX_IMAGE_BYTES,"oversized member: "+name)
    raw=z.read(info)
    require(sha(raw)==pins[name],"member hash mismatch: "+name)
    return raw

def decode(raw):
    with Image.open(io.BytesIO(raw)) as im:
        require(im.format in {"JPEG","PNG","WEBP"} and getattr(im,"n_frames",1)==1 and im.width*im.height<=MAX_PIXELS,"not a bounded static image")
        im.load()
        return im.convert("RGB")

def make_sheet(items,dest,author,font_path):
    size=(300,410); cols=4; rows=math.ceil(len(items)/cols)
    canvas=Image.new("RGB",(cols*size[0]+32,rows*size[1]+86),"#EEE9E2")
    draw=ImageDraw.Draw(canvas); font=ImageFont.truetype(str(font_path),15)
    large=ImageFont.truetype(str(font_path),24)
    draw.text((16,14),author,font=large,fill="#391B29")
    draw.text((16,46),"R260  •  SOURCE REVIEW ONLY",font=font,fill="#5B4C48")
    for i,(work,path,im) in enumerate(items):
        x=16+(i%cols)*size[0];y=78+(i//cols)*size[1]
        thumb=ImageOps.contain(im,(size[0]-22,size[1]-62),Image.Resampling.LANCZOS)
        canvas.paste(thumb,(x+(size[0]-thumb.width)//2,y))
        draw.text((x+10,y+size[1]-55),work,font=font,fill="#391B29")
        draw.text((x+10,y+size[1]-34),path[:36],font=font,fill="#5B4C48")
    canvas.save(dest,quality=91,subsampling=0)

def recover(base,out,font_path):
    plan=json.loads(PLAN.read_bytes()); raw_manifest=MANIFEST.read_bytes()
    require(git_blob(raw_manifest)==plan["manifestBlob"],"manifest Git pin differs")
    manifest=json.loads(raw_manifest); pins=manifest["files"]
    require(base.stat().st_size==manifest["bytes"],"wrong archive size")
    with base.open("rb") as f:
        require(hashlib.file_digest(f,"sha256").hexdigest()==manifest["sha256"],"wrong archive SHA-256")
    require(manifest["sha256"]==plan["sourceArchive"]["sha256"],"plan archive pin mismatch")
    require(not out.exists(),"output must be new")
    with zipfile.ZipFile(base) as z:
        names=z.namelist()
        require(len(names)==len(set(names)),"duplicate member")
        index=json.loads(read_pinned(z,pins,"wpf-index.json").decode("utf-8-sig"))
        rows=index["Works"]
        bypath={w["Path"].replace("\\","/"):w for w in rows if w.get("Path")}
        require(len(bypath)==sum(bool(w.get("Path")) for w in rows),"duplicate work path")
        out.mkdir(parents=True,exist_ok=False)
        (out/"originals").mkdir(); (out/"sheets").mkdir(); (out/"credits").mkdir()
        records=[]; groups={}; saved=set()
        for work in plan["works"]:
            w=bypath.get(work["work"]); cover=w.get("Cover","") if w else ""
            record={"work":work["work"],"author":work["author"],"historicalCover":cover,"state":"missing-exact-historical-cover"}
            if isinstance(cover,str) and cover in pins and cover in names and cover.startswith("covers/"):
                raw=read_pinned(z,pins,cover); im=decode(raw)
                dest=out/"originals"/cover
                if cover not in saved:
                    dest.parent.mkdir(parents=True,exist_ok=True)
                    dest.write_bytes(raw)
                    require(sha(dest.read_bytes())==pins[cover],"write verification failed")
                    saved.add(cover)
                record.update(state="exact-source-recovered-portrait-not-yet-reviewed",sha256=sha(raw),dimensions=list(im.size))
                groups.setdefault(work["author"],[]).append((work["work"],Path(cover).name,im))
            records.append(record)
        credits=[]
        for name in sorted(pins):
            if name.endswith("/cover-credits.json") or name=="cover-credits.json":
                if name not in names: continue
                raw=read_pinned(z,pins,name)
                json.loads(raw.decode("utf-8-sig"))
                dest=out/"credits"/name;dest.parent.mkdir(parents=True,exist_ok=True);dest.write_bytes(raw)
                credits.append({"path":name,"sha256":sha(raw)})
        for k,author in enumerate(plan["authors"],1):
            items=groups.get(author,[])
            for j in range(0,len(items),12):
                make_sheet(items[j:j+12],out/"sheets"/f"author-{k:02d}-{j//12+1:02d}.jpg",author,font_path)
        report={"schemaVersion":1,"archiveSha256":manifest["sha256"],"workCount":len(records),"exactHistoricalCoverWorks":sum(x["state"].startswith("exact") for x in records),"uniqueSourceFiles":len(saved),"credits":credits,"works":records,"portraitApprovalCount":0,"productionIntegrated":False}
        (out/"source-report.json").write_text(json.dumps(report,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
        return report

if __name__=="__main__":
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--base",required=True,type=Path)
    p.add_argument("--out",required=True,type=Path)
    p.add_argument("--font",required=True,type=Path,help="Existing local Greek-capable font, e.g. Georgia or DejaVu Sans")
    args=p.parse_args()
    r=recover(args.base,args.out,args.font)
    print(json.dumps({k:v for k,v in r.items() if k not in ("works","credits")},ensure_ascii=False))
