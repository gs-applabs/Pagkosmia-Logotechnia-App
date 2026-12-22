#!/usr/bin/env python3
"""Add the exact owner-approved central horizontal logo to the 20s R8 review.
Run with a checkout of gs-applabs/gs-applabs at the canonical logo commit.
No runtime replacement, no transformation of source pixels except proportional
scaling and compositing. Preserve audio packets from the unbranded review.
"""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess as sp
import tempfile
from PIL import Image

CENTRAL_COMMIT = "ef5c6ac71d949d00408c35ca853ed7e6705e6b62"
LOGO_PATH = "assets/GS-App-Labs-logo-horizontal.webp"
LOGO_SHA256 = "735abe69ce69ca8a22a3f408bdc3698d4ff46d1d45403a46c4748241292ab78e"
LOGO_BLOB = "dff319e73b7417eda10150dc59c15a634dd0221a"
GRAPH = "[1:v]format=rgba,split=3[a][b][c];[a]scale=400:-1,fade=t=in:st=0:d=0.5:alpha=1,fade=t=out:st=8.3:d=0.5:alpha=1[a1];[b]scale=300:-1,fade=t=in:st=8.8:d=0.3:alpha=1,fade=t=out:st=15.7:d=0.3:alpha=1[b1];[c]scale=450:-1,fade=t=in:st=16:d=0.6:alpha=1,fade=t=out:st=19.5:d=0.5:alpha=1[c1];[0:v][a1]overlay=x=(W-w)/2:y=930:enable='lt(t,8.8)'[v1];[v1][b1]overlay=x=W-w-60:y=28:enable='between(t,8.8,16)'[v2];[v2][c1]overlay=x=(W-w)/2:y=900:enable='gte(t,16)'[v]"

def sha(data):
    return hashlib.sha256(data).hexdigest()

def probe(path,*args):
    return json.loads(sp.check_output(["ffprobe","-v","error",*args,"-of","json",str(path)]))

def packet_hashes(path):
    return [p["data_hash"] for p in probe(path,"-select_streams","a:0","-show_packets","-show_data_hash","sha256","-show_entries","packet=data_hash")["packets"]]

def profile(path):
    v=probe(path,"-select_streams","v:0","-show_entries","stream=codec_name,width,height,r_frame_rate,nb_frames,duration")["streams"][0]
    if (v["codec_name"],v["width"],v["height"],v["r_frame_rate"],v["nb_frames"],v["duration"])!=("h264",1920,1080,"30/1","600","20.000000"):
        raise ValueError("Wrong 20s R8 profile")
    return v

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--central",required=True,type=Path)
    p.add_argument("--demo",required=True,type=Path)
    p.add_argument("--out",required=True,type=Path)
    a=p.parse_args()
    if a.out.exists() or a.out.resolve()==a.demo.resolve() or a.out.suffix.lower()!=".mp4":
        raise ValueError("Use a new review MP4 path")
    data=sp.check_output(["git","-C",str(a.central),"show",f"{CENTRAL_COMMIT}:{LOGO_PATH}"])
    if len(data)!=29376 or sha(data)!=LOGO_SHA256 or hashlib.sha1(f"blob {len(data)}\0".encode()+data).hexdigest()!=LOGO_BLOB:
        raise ValueError("Canonical horizontal logo mismatch")
    profile(a.demo)
    original_audio=packet_hashes(a.demo)
    if not original_audio:
        raise ValueError("Review audio absent")
    with tempfile.TemporaryDirectory(prefix="pgk-r8-brand-") as tmp:
        d=Path(tmp);(d/"original.webp").write_bytes(data)
        with Image.open(d/"original.webp") as im:
            if im.size!=(1892,578) or im.mode!="RGBA":
                raise ValueError("Canonical logo pixel format mismatch")
            im.save(d/"logo.png")
        candidate=d/"branded.mp4"
        sp.run(["ffmpeg","-hide_banner","-loglevel","error","-y","-threads","3","-i",str(a.demo),"-loop","1","-framerate","30","-i",str(d/"logo.png"),"-filter_complex_threads","2","-filter_complex",GRAPH,"-map","[v]","-map","0:a:0","-c:v","libx264","-preset","ultrafast","-crf","18","-pix_fmt","yuv420p","-threads","4","-c:a","copy","-t","20","-movflags","+faststart",str(candidate)],check=True)
        result=profile(candidate)
        if packet_hashes(candidate)!=original_audio:
            raise ValueError("Review audio packets changed")
        sp.run(["ffmpeg","-v","error","-xerror","-threads","3","-i",str(candidate),"-f","null","-"],check=True)
        a.out.parent.mkdir(parents=True,exist_ok=True)
        with a.out.open("xb") as f:
            f.write(candidate.read_bytes())
        report={"scope":"review only; no runtime promotion","canonicalCommit":CENTRAL_COMMIT,"logoSha256":LOGO_SHA256,"videoSha256":sha(candidate.read_bytes()),"identicalReviewAacPackets":len(original_audio),"profile":result}
        print(json.dumps(report,indent=2))
if __name__=="__main__":
    main()
