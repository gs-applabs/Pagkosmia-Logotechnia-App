#!/usr/bin/env python3
"""Reproduce the original recovered Spectrum R7 source, with one icon change.
Review-only; do not overwrite or admit any master or runtime pins.
"""
import argparse
from fractions import Fraction
import hashlib
import io
import json
from pathlib import Path
import shutil
import subprocess as sp
import sys
import tempfile
import zipfile

from PIL import Image, ImageDraw
from stage_r7_review import CENTRAL_COMMIT, PINS, ROOT, verify

SOURCE_BLOB = "508a8ad2ccc88e11177ffd8248afca808894c508"
PGK_ICON_BLOB = "a8c0f6b61d61b8f941490fa7c00db294a429e8c8"
SOURCE_FILES = {
    "App15-preview.ico", "GW.ico", "Media.ico", "chrono.ico", "enfia.ico",
    "kombos.ico", "news.ico", "pgk.ico", "icon-sha256.txt", "README-R7.md",
    "produce.sh", "sphere.py", "identity.py", "finals.py", "validate.py",
    "audio/OPSIS/OPSIS-Intro-A-V2-Blue-FHD-Sound.webm",
    "logos/s1/GS-App-Labs-logo-transparent.png",
}


def sha(data):
    return hashlib.sha256(data).hexdigest()


def blob(data):
    return hashlib.sha1(f"blob {len(data)}\0".encode()+data).hexdigest()


def central_file(central, path):
    return sp.check_output(["git", "-C", str(central), "show", f"{CENTRAL_COMMIT}:assets/intro-r7/{path}"])


def probe(path, *args):
    return json.loads(sp.check_output(["ffprobe", "-v", "error", *args, "-of", "json", str(path)]))


def packets(path):
    return [p["data_hash"] for p in probe(path, "-select_streams", "a:0", "-show_packets",
        "-show_data_hash", "sha256", "-show_entries", "packet=data_hash")["packets"]]


def profile(path):
    info = probe(path, "-show_streams", "-show_format")
    streams = info["streams"]
    if len(streams) != 2 or streams[0]["codec_type"] != "video" or streams[1]["codec_type"] != "audio":
        raise ValueError("Unexpected streams")
    v, a = streams
    if (v["width"], v["height"], v["codec_name"], a["codec_name"], v["r_frame_rate"]) != (1920,1080,"h264","aac","30/1"):
        raise ValueError("R7 codec, size or frame rate mismatch")
    times = sorted(int(p["pts"]) for p in probe(path, "-select_streams", "v:0", "-show_packets", "-show_entries", "packet=pts")["packets"])
    if len(times) != 450 or any(Fraction(t)*Fraction(v["time_base"]) != Fraction(i,30) for i,t in enumerate(times)):
        raise ValueError("R7 exact 30 FPS timestamps mismatch")
    if abs(float(v["duration"])-15) > .001 or abs(float(a["duration"])-15) > .02:
        raise ValueError("R7 duration mismatch")
    return {"width":1920,"height":1080,"fps":30,"frames":450,"videoDuration":v["duration"],"audioDuration":a["duration"]}


def extract_source(archive, directory):
    if blob(archive) != SOURCE_BLOB:
        raise ValueError("Recovered source Git blob mismatch")
    with zipfile.ZipFile(io.BytesIO(archive)) as z:
        if len(z.namelist()) != len(SOURCE_FILES) or set(z.namelist()) != SOURCE_FILES or z.testzip() is not None:
            raise ValueError("Recovered source archive differs")
        for name in sorted(SOURCE_FILES):
            p = directory / name
            p.parent.mkdir(parents=True, exist_ok=True)
            p.write_bytes(z.read(name))
    for line in (directory/"icon-sha256.txt").read_text(encoding="utf-8").splitlines():
        digest, name = line.split()
        if sha((directory/name).read_bytes()) != digest:
            raise ValueError("Recovered source icon differs: "+name)


def contact(video, out):
    frames = [0, 69, 100, 150, 190, 245, 300, 347, 355, 375, 410, 449]
    sheet = Image.new("RGB",(4*480,3*300),"#101722")
    draw=ImageDraw.Draw(sheet)
    for i, frame in enumerate(frames):
        # Accurate decode from frame zero, not keyframe seek.
        raw=sp.check_output(["ffmpeg","-v","error","-i",str(video),"-vf",
            f"select=eq(n\\,{frame}),scale=480:270","-frames:v","1","-f","image2pipe","-vcodec","png","-"])
        with Image.open(io.BytesIO(raw)) as im:
            x,y=(i%4)*480,(i//4)*300
            sheet.paste(im.convert("RGB"),(x,y))
            draw.text((x+10,y+276),f"Frame {frame} · {frame/30:.2f} s",fill="white")
    sheet.save(out,quality=92)


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--central",type=Path,required=True)
    parser.add_argument("--out",type=Path,required=True)
    args=parser.parse_args()
    central,out=args.central.resolve(),args.out.resolve()
    if out.exists() or out.is_relative_to(ROOT/"tools/intro/master"):
        raise ValueError("Use a new isolated output directory")
    if sp.check_output(["git","-C",str(central),"rev-parse","HEAD"],text=True).strip()!=CENTRAL_COMMIT:
        raise ValueError("Wrong central commit")
    source=central_file(central,"Spectrum-R7-Recovered-Source.zip")
    old_video=central_file(central,"Literature.mp4")
    old_poster=central_file(central,"posters/Literature.png")
    verify(old_video,*PINS["Literature.mp4"][1:])
    verify(old_poster,*PINS["posters/Literature.png"][1:])
    icon=(ROOT/"PGK.Desktop.Wpf/Resources/App15-preview.ico").read_bytes()
    if blob(icon)!=PGK_ICON_BLOB:
        raise ValueError("Current app icon changed; reconcile before rendering")
    with tempfile.TemporaryDirectory(prefix="pgk-r7-source-") as tmp:
        work=Path(tmp)
        extract_source(source,work)
        previous_icon=sha((work/"pgk.ico").read_bytes())
        if previous_icon==sha(icon):
            raise ValueError("No icon change needed")
        (work/"pgk.ico").write_bytes(icon)
        (work/"spectrum/posters").mkdir(parents=True)
        # Reuse the exact original native-30-FPS generator. Only PGK's ICO
        # changes; regenerate its common orbit and its own final scene.
        for command in (["finals.py","9","export"],["sphere.py"],["finals.py","1"]):
            sp.run([sys.executable,*command],cwd=work,check=True)
        original=work/"original-r7.mp4"
        original.write_bytes(old_video)
        before=profile(original)
        rendered=work/"spectrum/Literature.mp4"
        profile(rendered)
        candidate=work/"Literature-r7-current-icon-review.mp4"
        # Preserve the exact AAC packets from the recovered R7, rather than
        # using the source generator's fresh audio encode.
        sp.run(["ffmpeg","-v","error","-y","-i",str(rendered),"-i",str(original),
            "-map","0:v:0","-map","1:a:0","-c","copy","-movflags","+faststart",str(candidate)],check=True)
        after=profile(candidate)
        audio=packets(original)
        if not audio or audio!=packets(candidate):
            raise ValueError("Original R7 AAC packets changed")
        sp.run(["ffmpeg","-v","error","-xerror","-threads","2","-i",str(candidate),"-f","null","-"],check=True)
        poster=work/"spectrum/posters/Literature.png"
        with Image.open(poster) as im:
            im.load()
            if im.size!=(1920,1080):
                raise ValueError("Candidate poster size mismatch")
        out.mkdir(parents=True,exist_ok=False)
        try:
            shutil.copyfile(candidate,out/candidate.name)
            shutil.copyfile(poster,out/"Literature-r7-current-icon-poster.png")
            (out/"original-r7-poster.png").write_bytes(old_poster)
            contact(candidate,out/"contact-sheet.jpg")
            report={"scope":"review only; no approval or activation","centralCommit":CENTRAL_COMMIT,
                "sourceArchiveGitBlob":SOURCE_BLOB,"sourceArchiveSha256":sha(source),
                "sourceVideoSha256":sha(old_video),"sourcePosterSha256":sha(old_poster),
                "previousPgkIconSha256":previous_icon,"currentPgkIconGitBlob":PGK_ICON_BLOB,"currentPgkIconSha256":sha(icon),
                "candidateVideoSha256":sha(candidate.read_bytes()),"candidatePosterSha256":sha(poster.read_bytes()),
                "sourceProfile":before,"candidateProfile":after,"identicalAacPackets":len(audio),
                "changedSourceInput":"pgk.ico only; original native 30 FPS generator reused",
                "limitations":["Other apps' recovered icon inputs unchanged, independent family lineup review pending",
                    "Opening OPSIS source cadence unchanged; generated orbit/final scene at 30 FPS",
                    "Re-render can differ from original compression/font rendering; no pixel-identity claim",
                    "No master, build pin or installer activation"]}
            (out/"render-report.json").write_text(json.dumps(report,indent=2)+"\n",encoding="utf-8")
        except Exception:
            shutil.rmtree(out)
            raise
        print(f"PASS R7 source-based current icon review: 450 frames, {len(audio)} identical AAC packets")


if __name__=="__main__":
    main()
