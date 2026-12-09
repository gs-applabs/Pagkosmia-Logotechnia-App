#!/usr/bin/env python3
"""Offline, non-destructive provisional illustration import for exact R260.
Usage: python pgk_import_pass30.py BASE.zip --output NEW_DIRECTORY --prepare-script REPO/tools/prepare_corpus.py --apply
Without --apply, audit only. Requires Pillow. Never overwrites the original.
"""
import argparse, collections, hashlib, io, json, os, re, shutil, subprocess, sys, tempfile, zipfile
from pathlib import Path, PurePosixPath
from PIL import Image, ImageChops
BASE_SHA="9f216e9a61103398598e45fcac3ae24641a353b357dcfd0e9387b418377d9ff0"
def sha(b): return hashlib.sha256(b).hexdigest()
def digest(p):
    with p.open("rb") as f: return hashlib.file_digest(f,"sha256").hexdigest()
def load(p): return json.loads(p.read_text(encoding="utf-8-sig"))
def dump(p,v): p.write_text(json.dumps(v,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
def safe(n):
    p=PurePosixPath(n)
    if p.is_absolute() or ".." in p.parts or "\\" in n or ":" in n or not p.parts: raise ValueError("Unsafe ZIP path")
    return p
def art_path(b):
    a=b.get("asset")
    return "figures/"+a if isinstance(a,str) and not a.startswith("figures/") else a
def fingerprint(im):
    x=im.convert("L").resize((9,8),Image.Resampling.LANCZOS)
    px=list(x.getdata()); return sum((px[y*9+k]>px[y*9+k+1])<<(y*8+k) for y in range(8) for k in range(8))
def verify_image(raw,j):
    if sha(raw)!=j["sha256"]: raise ValueError("Image SHA mismatch")
    v=j.get("layout_review",{})
    if v.get("sha256")!=sha(raw) or v.get("single_narrative_scene") is not True or any(v.get(k) is not False for k in ("poster","collage","overlay_text")): raise ValueError("Layout review missing")
    if raw[:4]!=b"RIFF" or raw[8:12]!=b"WEBP": raise ValueError("Not WebP")
    # Inspect RIFF chunk headers: only actual lossless VP8L; no animation.
    pos=12; chunks=[]
    while pos+8<=len(raw):
        kind=raw[pos:pos+4]; n=int.from_bytes(raw[pos+4:pos+8],"little")
        if pos+8+n>len(raw): raise ValueError("Invalid RIFF chunk")
        chunks.append(kind);pos+=8+n+(n%2)
    if b"VP8L" not in chunks or b"VP8 " in chunks or b"ANIM" in chunks: raise ValueError("Not static lossless WebP")
    with Image.open(io.BytesIO(raw)) as im:
        im.load()
        if im.format!="WEBP" or min(im.size)<1000 or im.width>im.height or list(im.size)!=j["dimensions"]: raise ValueError("Print/layout dimensions")
        # Reject strongly colored images; subtle scan/ink tones permitted.
        rgb=im.convert("RGB").resize((128,128))
        if sum(max(p)-min(p)>20 for p in rgb.getdata())>128*128*0.02: raise ValueError("Not monochrome")
        return fingerprint(im)
def bind(j,b):
    if b.get("kind")!="paragraph" or not isinstance(b.get("el"),str) or not b["el"].strip(): raise ValueError("Greek paragraph unavailable")
    g=sha(b["el"].encode("utf-8")); known=j.get("anchor_greek_sha256")
    if known:
        if known!=g: raise ValueError("Greek anchor hash changed")
    else:
        source=j.get("source_evidence",{}).get("source_sha256")
        if not source or not any(isinstance(b.get(k),str) and sha(b[k].encode("utf-8"))==source for k in ("fr","en","de","it","es","ru")): raise ValueError("Source evidence does not match canonical paragraph")
    return g
def inspect_books(base, ledger):
    out=[]
    for row in ledger["works"]:
        w=row["work"]; book=load(base/safe(w)); refs={}; narrative=set()
        for b in book["blocks"]:
            if b.get("kind") not in ("art","figure"): continue
            p=art_path(b)
            if not isinstance(p,str): continue
            safe(p)
            if not (base/p).is_file(): continue
            h=digest(base/p);refs[h]=p
            role=str(b.get("artRole","")).lower()
            if role=="narrative-scene": narrative.add(h)
        r=dict(row);r["existing_distinct_art_references"]=len(refs);r["explicit_narrative_references"]=len(narrative)
        r["minimum_gap_if_all_referenced_art_eligible"]=max(0,5-len(refs))
        r["final_editorial_remaining"]=None
        out.append(r)
    return out
def apply_to_stage(stage,bundle,ledger,jobs):
    """Apply provisionally eligible art to a disposable, already validated stage."""
    before=inspect_books(stage,ledger)
    allfig={digest(p) for p in (stage/"figures").rglob("*") if p.is_file()}
    results=[]; changed={}
    for j in jobs:
        id=j["block_id"];w=j["work"]
        result={"work":w,"id":id}
        if not j.get("integration_eligible_provisional"):
            results.append(dict(result,status="HELD",reason="Editorial or anchor issue"));continue
        try:
            raw=(bundle/safe(j["source_png"])).read_bytes();fp=verify_image(raw,j)
            if sha(raw) in allfig:raise ValueError("Exact duplicate asset")
            book=changed.get(w)
            if book is None:book=load(stage/safe(w))
            blocks=book["blocks"];anchor=j["anchor"]
            found=[i for i,b in enumerate(blocks) if b.get("id")==anchor]
            if len(found)!=1:raise ValueError("Anchor absent or ambiguous")
            at=found[0]; g=bind(j,blocks[at])
            if any(b.get("id")==id for b in blocks):raise ValueError("Block already exists")
            for b in blocks:
                if b.get("kind") not in ("art","figure"):continue
                p=art_path(b)
                if not isinstance(p,str) or not (stage/safe(p)).is_file():continue
                ev=b.get("sceneEvidence") or {}
                if anchor in ev.get("anchorBlockIds",[]):raise ValueError("Existing art already at this narrative anchor")
                with Image.open(stage/p) as im: dist=(fp^fingerprint(im)).bit_count()
                if dist<=5:raise ValueError("Possible visual duplicate")
            # Also hold if an existing art block directly neighbors the anchor.
            if any(b.get("kind") in ("art","figure") for b in blocks[max(0,at-1):at+2]):raise ValueError("Adjacent pre-existing artwork needs manual comparison")
            if not isinstance(id,str) or not re.fullmatch(r"[A-Za-z0-9_-]+",id): raise ValueError("Invalid illustration ID")
            dest="v08/"+id+".webp"
            art={"id":id,"kind":"art","asset":dest,"caption":j["caption"],"origin":"original-AI-engraving","artRole":"narrative-scene","illustrationStatus":"provisional-editorial-review","sceneEvidence":{"work":w,"anchorBlockIds":[anchor],"anchorGreekSha256":g},"visualCanonCharacters":j.get("canonical_characters",[]),"assetSha256":sha(raw),"visualReviewFlags":j["review_flags"]}
            path=stage/"figures"/dest
            if path.exists():raise ValueError("Asset path exists")
            path.parent.mkdir(parents=True,exist_ok=True);path.write_bytes(raw)
            blocks.insert(at+1,art);changed[w]=book;allfig.add(sha(raw))
            results.append(dict(result,status="INSERTED_IN_STAGING",asset="figures/"+dest,anchor=anchor,anchorGreekSha256=g))
        except (ValueError,KeyError,OSError) as exc:results.append(dict(result,status="HELD",reason=str(exc)))
    for w,book in changed.items():
        prev=load(stage/safe(w))
        if [b for b in prev["blocks"] if b.get("kind") not in ("art","figure")] != [b for b in book["blocks"] if b.get("kind") not in ("art","figure")]:raise ValueError("Text changed "+w)
        if len({b["id"] for b in book["blocks"]})!=len(book["blocks"]):raise ValueError("Duplicate ID")
        dump(stage/safe(w),book)
    after=inspect_books(stage,ledger)
    return before,after,results

def execute(base,bundle,out,prepare,apply,report):
    if digest(base)!=BASE_SHA: raise ValueError("Expected exact R260 data archive; do not use R202 or a newer archive without reconciliation")
    if apply and (out.exists() or not prepare or not prepare.is_file()): raise ValueError("Require absent output directory and official prepare_corpus.py")
    ledger=load(bundle/"PGK-pass30-book-inventory.json")
    jobs=load(bundle/"manifest.json")["jobs"]
    with tempfile.TemporaryDirectory(prefix="pgk-pass30-",dir=out.parent if apply else None) as tmp:
        stage=Path(tmp)/"corpus";stage.mkdir()
        with zipfile.ZipFile(base) as z:
            names=z.namelist()
            if len(names)!=len(set(names)):raise ValueError("Duplicate archive members")
            for n in names:
                p=stage/safe(n)
                if n.endswith("/"):p.mkdir(parents=True,exist_ok=True);continue
                p.parent.mkdir(parents=True,exist_ok=True)
                with z.open(n) as src,p.open("wb") as dst: shutil.copyfileobj(src,dst)
        if (stage/"CI-FIXTURE.txt").exists(): raise ValueError("Fixture forbidden")
        before,after,results=apply_to_stage(stage,bundle,ledger,jobs)
        if apply:
            subprocess.run([sys.executable,str(prepare.resolve()),str(stage)],check=True)
            if not (stage/"wpf-index.json").exists():raise ValueError("Index rebuild missing")
            idx=load(stage/"wpf-index.json")
            for r in results:
                if r["status"]=="INSERTED_IN_STAGING" and r["asset"] not in idx["Artwork"]:raise ValueError("New art missing in rebuilt index")
            # Move only after checks succeed; no source archive mutation.
            if out.exists():raise ValueError("Output appeared during import")
            os.rename(stage,out)
        dump(report,{"status":"APPLIED_TO_NEW_CORPUS" if apply else "DRY_RUN_ONLY","baseSha256":BASE_SHA,"before":before,"after":after,"images":results,"insertedInStaging":sum(r["status"]=="INSERTED_IN_STAGING" for r in results),"finalEditorialCertification":False,"exportsRebuilt":False})
def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument("base",type=Path);p.add_argument("--output",type=Path,required=True);p.add_argument("--bundle",type=Path,required=True);p.add_argument("--prepare-script",type=Path);p.add_argument("--apply",action="store_true");p.add_argument("--report",type=Path,default=Path("PGK-pass30-actual-audit.json"))
    a=p.parse_args();execute(a.base,a.bundle.resolve(),a.output.resolve(),a.prepare_script,a.apply,a.report)
if __name__=="__main__":main()
