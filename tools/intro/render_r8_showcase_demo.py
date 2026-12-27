#!/usr/bin/env python3
"""Review-only R8 20s storyboard, from immutable real R7/fixture evidence.
The horizontal company logo is unresolved. Omit the old wordmark, do not
invent a substitute. Never use this output as the approved runtime intro.
Requires local ffmpeg/ffprobe, Pillow, numpy, DejaVu Sans/Serif fonts.
"""
import argparse
import hashlib
import io
import json
from pathlib import Path
import subprocess as sp
import tempfile
import zipfile
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

R7_ZIP = "f216f3393fa3bed78aa845ae22466fe03e058d8208fb674fc5da6d62d3288d8d"
UI_ZIP = "bd591bc9c127aa3a555a57043fb812cf874715738cb254a3c4cd73c8ce3c86f7"
VIDEO = "60f22c51816a580c4e2877c05868f2af513af39029efd00379f0b416e616cb56"
POSTER = "8eb6877a91f0a6d8f13e57424dfd4a5d71c3b9d17fa48c73c3c4b9e2cda601e4"
W,H=1920,1080
SCENES=[
 ("reader-triple-dark.png","Πρωτότυπα &\nμεταφράσεις","Παράλληλη ανάγνωση","Ελληνικά · Αγγλικά · Πρωτότυπο"),
 ("comparison-Ιβουάρ.png","Συγκριτική\nλογοτεχνία","Αναζήτηση και μελέτη χωρίων","Πηγές · Παραπομπές · Σημειώσεις"),
 ("a5-spread.png","Εκδοτικό\nεργαστήριο","Φυσική προεπισκόπηση Α5","Αντικριστές σελίδες · Εξαγωγές"),
]

def digest(data):
    return hashlib.sha256(data).hexdigest()

def exact(data,pin):
    if digest(data)!=pin:
        raise ValueError("Immutable review input differs")
    return data

def render(r7_zip,ui_zip,out,font_dir):
    if out.exists():
        raise ValueError("New review output required")
    # Read selected ZIP members only; never extract arbitrary paths.
    r7=zipfile.ZipFile(io.BytesIO(exact(r7_zip.read_bytes(),R7_ZIP)))
    z=zipfile.ZipFile(io.BytesIO(exact(ui_zip.read_bytes(),UI_ZIP)))
    video=exact(r7.read("Literature-r7-current-icon-review.mp4"),VIDEO)
    poster=exact(r7.read("Literature-r7-current-icon-poster.png"),POSTER)
    font=font_dir/"DejaVuSans.ttf"
    serif=font_dir/"DejaVuSerif.ttf"
    bold=font_dir/"DejaVuSans-Bold.ttf"
    def f(n,s=font):
        return ImageFont.truetype(str(s),n)
    y,x=np.mgrid[0:H,0:W]
    rng=np.random.default_rng(42)
    base=np.zeros((H,W,3),float); base[:]=[8,14,29]
    for cx,cy,r,col in [(1400,530,900,[50,22,55]),(300,220,780,[11,31,65]),(1200,1100,1000,[34,13,22])]:
        base+=np.exp(-((x-cx)**2+(y-cy)**2)/(r*r))[:,:,None]*np.array(col)
    base+=rng.normal(0,.35,(H,W,1))
    bg=Image.fromarray(np.uint8(np.clip(base,0,255)),"RGB")
    with tempfile.TemporaryDirectory(prefix="pgk-r8-review-") as tmp:
        d=Path(tmp); src=d/"source.mp4"; src.write_bytes(video)
        for i,(name,title,sub,detail) in enumerate(SCENES,1):
            im=bg.copy().convert("RGBA"); draw=ImageDraw.Draw(im)
            for k in range(3):
                draw.arc((740+k*21,-260+k*21,2220-k*21,1290-k*21),200,345,fill=(146,103,114,80),width=2)
            for j in range(100):
                a=int(rng.integers(0,W)); b=int(rng.integers(0,H))
                draw.ellipse((a,b,a+2,b+2),fill=(160,146,153,100))
            draw.line((108,172,510,172),fill="#cba66a",width=3)
            draw.text((108,113),f"0{i} / 03   •   ΕΠΙΛΟΓΗ ΔΥΝΑΤΟΤΗΤΩΝ",font=f(23,bold),fill="#ddba7e")
            yy=290
            for line in title.split("\n"):
                draw.text((108,yy),line,font=f(56,serif),fill="#fff5e3"); yy+=75
            draw.text((112,yy+40),sub,font=f(28),fill="#dbc6af")
            draw.text((112,yy+89),detail,font=f(24),fill="#b5bccc")
            draw.text((112,950),"ΠΡΑΓΜΑΤΙΚΗ ΛΗΨΗ ΕΦΑΡΜΟΓΗΣ · ΔΕΔΟΜΕΝΑ ΔΟΚΙΜΗΣ",font=f(17,bold),fill="#9aa9bd")
            for j in range(3):
                draw.rounded_rectangle((112+j*58,1000,158+j*58,1006),radius=3,fill="#d4b578" if j==i-1 else "#4c4a60")
            screenshot=Image.open(io.BytesIO(z.read("visual-CI-FIXTURE/"+name))).convert("RGB")
            screenshot.thumbnail((1118,824),Image.Resampling.LANCZOS)
            xx=733+(1118-screenshot.width)//2; yy=139+(824-screenshot.height)//2
            shadow=Image.new("RGBA",(W,H)); sd=ImageDraw.Draw(shadow)
            sd.rounded_rectangle((xx-14,yy-14,xx+screenshot.width+14,yy+screenshot.height+14),radius=15,fill=(0,0,0,205))
            im=Image.alpha_composite(im,shadow.filter(ImageFilter.GaussianBlur(25))); draw=ImageDraw.Draw(im)
            draw.rounded_rectangle((xx-5,yy-5,xx+screenshot.width+5,yy+screenshot.height+5),radius=7,fill="#b6976b")
            im.paste(screenshot,(xx,yy))
            im.convert("RGB").save(d/f"feature{i}.png")
        # Only the obsolete plain corporate-name lettering is removed in this
        # review composition. The original source poster is left untouched.
        original=Image.open(io.BytesIO(poster)).convert("RGB")
        v=np.asarray(original).copy().astype(float)
        top,bottom,left,right=951,1008,815,1105
        row1=v[top-1,left:right,:]; row2=v[bottom,left:right,:]
        for j in range(top,bottom):
            a=(j-top+1)/(bottom-top+1)
            v[j,left:right,:]=row1*(1-a)+row2*a
        mask=Image.new("L",original.size); draw=ImageDraw.Draw(mask)
        draw.rectangle((left+6,top+6,right-6,bottom-6),fill=255)
        Image.composite(Image.fromarray(np.uint8(v)),original,mask.filter(ImageFilter.GaussianBlur(5))).save(d/"end.png")
        def ff(*args):
            sp.run(["ffmpeg","-hide_banner","-loglevel","error","-y",*map(str,args)],check=True)
        codec=["-an","-c:v","libx264","-preset","ultrafast","-crf","20","-pix_fmt","yuv420p","-threads","3"]
        ff("-threads","3","-i",src,"-vf","trim=end_frame=264,setpts=PTS-STARTPTS,fade=t=out:s=254:n=10","-frames:v","264","-r","30",*codec,d/"orbit.mp4")
        for i in range(1,4):
            ff("-loop","1","-framerate","30","-i",d/f"feature{i}.png","-vf",
                "scale=2048:1152,zoompan=z='1.0+0.026*on/71':x='iw/2-iw/zoom/2':y='ih/2-ih/zoom/2':d=1:s=1920x1080:fps=30,fade=t=in:s=0:n=9,fade=t=out:s=63:n=9",
                "-frames:v","72",*codec,d/f"part{i}.mp4")
        ff("-loop","1","-framerate","30","-i",d/"end.png","-vf",
            "scale=2048:1152,zoompan=z='1.025-0.025*on/119':x='iw/2-iw/zoom/2':y='ih/2-ih/zoom/2':d=1:s=1920x1080:fps=30,fade=t=in:s=0:n=12,fade=t=out:s=105:n=15",
            "-frames:v","120",*codec,d/"end.mp4")
        (d/"list.txt").write_text("".join(f"file '{name}.mp4'\n" for name in ["orbit","part1","part2","part3","end"]),encoding="utf-8")
        candidate=d/"R8-demo.mp4"
        ff("-f","concat","-safe","0","-i",d/"list.txt","-i",src,"-map","0:v:0","-map","1:a:0","-af",
            "atempo=0.75,apad,atrim=duration=20,afade=t=out:st=19:d=1","-c:v","copy","-c:a","aac","-b:a","192k","-t","20","-movflags","+faststart",candidate)
        sp.run(["ffmpeg","-v","error","-xerror","-threads","3","-i",str(candidate),"-f","null","-"],check=True)
        info=json.loads(sp.check_output(["ffprobe","-v","error","-show_entries","stream=codec_name,width,height,r_frame_rate,nb_frames,duration:format=duration,size","-of","json",str(candidate)]))
        v=info["streams"][0]
        if (v["width"],v["height"],v["r_frame_rate"],v["nb_frames"],v["duration"])!=(1920,1080,"30/1","600","20.000000"):
            raise ValueError("Unexpected demo profile")
        # Only the explicit review output directory is written.
        out.mkdir(parents=True,exist_ok=False)
        data=candidate.read_bytes()
        (out/"PGK-Spectrum-R8-demo-20sec.mp4").write_bytes(data)
        (out/"review-report.json").write_text(json.dumps({"scope":"review only, corporate lockup absent; no runtime activation",
            "r7Artifact":17524696879,"uiArtifact":17519147663,
            "sha256":digest(data),"profile":info,"audio":"R7 soundtrack at 0.75 tempo, AAC reencoded; draft only",
            "actualScreenshots":"synthetic CI fixture, no real corpus claims"},ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
        sheet=Image.new("RGB",(960,4*292),"#101420"); draw=ImageDraw.Draw(sheet)
        for i,t in enumerate([2,5,8.5,9.9,12.1,14.7,17,18.7]):
            raw=sp.check_output(["ffmpeg","-v","error","-ss",str(t),"-i",str(candidate),"-vf","scale=480:270","-frames:v","1","-f","image2pipe","-vcodec","png","-threads","1","-"])
            x,y=i%2*480,i//2*292
            sheet.paste(Image.open(io.BytesIO(raw)).convert("RGB"),(x,y))
            draw.text((x+7,y+273),f"{t:04.1f} s",fill="white")
        sheet.save(out/"contact-sheet.jpg",quality=92)

if __name__=="__main__":
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--r7-artifact",required=True,type=Path)
    p.add_argument("--ui-artifact",required=True,type=Path)
    p.add_argument("--out",required=True,type=Path)
    p.add_argument("--fonts",type=Path,default=Path("/usr/share/fonts/truetype/dejavu"))
    a=p.parse_args()
    render(a.r7_artifact,a.ui_artifact,a.out,a.fonts)
