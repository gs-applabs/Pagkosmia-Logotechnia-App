#!/usr/bin/env python3
"""R4 first two author groups. Reuse verified public artifact, not full R260.
Only approved source metadata and exact bytes; no runtime or distribution claim.
Portrait metadata from Commons, exact published SHA1 + byte length + dimensions.
"""
import argparse,hashlib,io,json,zipfile,urllib.request
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
from render_r4_series import render,require,sha

ROOT=Path(__file__).resolve().parents[1]
DATA=ROOT/"data/visual-staging/r4-series"
ARTIFACT_SHA="a93be8b5985d7f8c31ae1722f9e125605f49b74e8a561dba3d249505ab703a31"
PORTRAITS={
 "Βίκτωρ Ουγκώ": {"id":"hugo-carjat-1876","url":"https://upload.wikimedia.org/wikipedia/commons/8/88/Victor_Hugo_by_%C3%89tienne_Carjat_1876.jpg","source":"https://commons.wikimedia.org/w/index.php?title=File:Victor_Hugo_by_Étienne_Carjat_1876.jpg&oldid=1304283667","creator":"Étienne Carjat","date":"1876, published 1885","rights":"Public domain, PD-Art, PD-old-100-expired; see source.","sha1":"d70cae011a991ffa449439af71b7c000fda2bbc2","bytes":91349,"dimensions":[680,890]},
 "Ιούλιος Βερν": {"id":"verne-nadar","url":"https://upload.wikimedia.org/wikipedia/commons/a/af/Atelier_Nadar_-_Jules_Verne.jpg","source":"https://commons.wikimedia.org/w/index.php?title=File:Atelier_Nadar_-_Jules_Verne.jpg&oldid=1067801737","creator":"Atelier Nadar","date":"1870–1905","rights":"Public Domain Mark; BnF Gallica; final territory review pending.","sha1":"a12bf069f03fcfabff5b409b939ed5b1e48e5883","bytes":157566,"dimensions":[1024,1324]}
}
def fetch_portrait(meta,asset_root):
    dest=asset_root/(meta["id"]+".jpg")
    if dest.exists():
        raw=dest.read_bytes()
    else:
        req=urllib.request.Request(meta["url"],headers={"User-Agent":"PGK-R4-EditorialReview/1.0 (https://github.com/gs-applabs/Pagkosmia-Logotechnia-App)"})
        with urllib.request.urlopen(req,timeout=40) as res:
            raw=res.read(meta["bytes"]+1)
    require(len(raw)==meta["bytes"] and hashlib.sha1(raw).hexdigest()==meta["sha1"],"portrait source bytes differ")
    with Image.open(io.BytesIO(raw)) as im:
        require(im.format=="JPEG" and list(im.size)==meta["dimensions"] and im.n_frames==1,"portrait profile differs")
        im.load()
    if not dest.exists(): dest.write_bytes(raw)
    return dest

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--archive",required=True,type=Path)
    p.add_argument("--assets",required=True,type=Path)
    p.add_argument("--out",required=True,type=Path)
    p.add_argument("--regular",required=True,type=Path)
    p.add_argument("--bold",required=True,type=Path)
    a=p.parse_args()
    require(not a.assets.exists() and not a.out.exists(),"new directories required")
    require(sha(a.archive.read_bytes())==ARTIFACT_SHA,"source artifact digest differs")
    plan=json.loads((DATA/"plan.json").read_bytes());review=json.loads((DATA/"hugo-verne-crops.json").read_bytes())
    # Select the 23 verified works; don't create empty placeholder faces for others.
    plan["works"]=[w for w in plan["works"] if w["author"] in PORTRAITS]
    require(len(plan["works"])==23 and len(review["works"])==22,"batch scope mismatch")
    a.assets.mkdir()
    with zipfile.ZipFile(a.archive) as z:
        names=z.namelist();require(len(names)==len(set(names)),"duplicate artifact member")
        for r in review["works"].values():
            i=r["illustration"];name=i["file"];info=z.getinfo(name)
            require(info.file_size<=16*1024*1024 and name.startswith("originals/covers/") and ".." not in name.split("/"),"unsafe source")
            raw=z.read(info);require(sha(raw)==i["sha256"],"old artwork bytes differ")
            dest=a.assets/name;dest.parent.mkdir(parents=True,exist_ok=True)
            dest.write_bytes(raw)
    receipts={}
    for author,meta in PORTRAITS.items():
        try:
            dest=fetch_portrait(meta,a.assets)
            digest=sha(dest.read_bytes())
            review["authors"][author]={"author":author,"file":dest.name,"sha256":digest,"reviewed":True,"provenance":meta["source"]+"; "+meta["creator"]+"; "+meta["rights"]}
            receipts[author]={**meta,"sha256":digest,"status":"exact-source-bytes; rendered review only"}
        except Exception as e:
            receipts[author]={**meta,"status":"source-unavailable","error":str(e)}
    r=render(plan,review,a.assets,DATA/"approved-fantine-front.png",a.out,a.regular,a.bold)
    for author,meta in PORTRAITS.items():
        rows=[w for w in r["works"] if w["author"]==author];columns=4;cw,ch=345,510
        for face in ("front","back"):
            faces=[w for w in rows if face+"Sha256" in w]
            if not faces:continue
            sheet=Image.new("RGB",(columns*cw+40,((len(faces)+columns-1)//columns)*ch+100),"#e8e4df")
            d=ImageDraw.Draw(sheet);d.text((20,20),author+" · R4 · "+face,font=ImageFont.truetype(str(a.regular),29),fill="#391b29")
            for n,w in enumerate(faces):
                name=w["work"].removesuffix(".json").replace("/","--")+"-"+face+".png"
                with Image.open(a.out/name) as im:
                    require(im.size==(1748,2480) and im.n_frames==1 and im.info.get("dpi",(0,))[0]>299,"incorrect face")
                    require(sha((a.out/name).read_bytes())==w[face+"Sha256"],"output hash mismatch")
                    pic=im.copy();pic.thumbnail((cw-20,ch-30));x=20+(n%columns)*cw;y=80+(n//columns)*ch
                    sheet.paste(pic,(x+(cw-pic.width)//2,y))
            sheet.save(a.out/(meta["id"]+"-"+face+"-sheet.jpg"),quality=92,subsampling=0)
        if author in review["authors"]:
            # Preserve the exact retrieved JPEG with receipts, never generated.
            (a.out/(meta["id"]+".jpg")).write_bytes((a.assets/(meta["id"]+".jpg")).read_bytes())
    (a.out/"portrait-source-receipts.json").write_text(json.dumps(receipts,ensure_ascii=False,indent=2)+"\n")
    fronts=sum("frontSha256" in w for w in r["works"]);backs=sum("backSha256" in w for w in r["works"])
    print(json.dumps({"fronts":fronts,"backs":backs,"portraitSources":sum("sha256" in x for x in receipts.values()),"certified":0}))
    require(fronts==23,"incomplete front batch")
    # Keep useful fronts as artifacts even if one of the remote sources failed.
    require(backs==23,"portrait/backcover source recovery incomplete")

if __name__=="__main__":main()
