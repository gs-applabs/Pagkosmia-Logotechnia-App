#!/usr/bin/env python3
"""Render a REVIEW-ONLY candidate of the R5 PGK intro, never replace the master.
The original final-frame logo is identified from the repository's approved poster.
No guesswork about the rotating opening lineup; report this as a separate review gate.
"""
import argparse, hashlib, json, subprocess, sys
from pathlib import Path
import cv2
import numpy as np
import cairosvg

ROOT = Path(__file__).resolve().parents[2]
MASTER = ROOT / "tools/intro/master/intro.webm"
POSTER = ROOT / "PGK.Desktop.Wpf/Intro/poster-clean.png"
LOGO = ROOT / "PGK.Desktop.Wpf/Resources/App15-preview.svg"
EXPECTED = "2c282e6347563b6db58bab4bd5a49230d8f5ece1220b62a8714fc81e22046074"
W,H,FPS = 1920,1080,20
# Manually inspected original 1920x1080 poster: final central mark only.
X,Y,S = 822,222,276
def digest(p): return hashlib.sha256(p.read_bytes()).hexdigest()
def probe(p, *args):
    return json.loads(subprocess.check_output(["ffprobe","-v","error",*args,"-of","json",str(p)]))
def audio_packets(p):
    return [x["data_hash"] for x in probe(p,"-select_streams","a:0","-show_packets","-show_data_hash","sha256","-show_entries","packet=data_hash")["packets"]]
def read_exact(pipe,n):
    out=bytearray()
    while len(out)<n:
        chunk=pipe.read(n-len(out))
        if not chunk: break
        out.extend(chunk)
    if not out:return None
    if len(out)!=n:raise RuntimeError("partial decoded frame")
    return np.frombuffer(out,dtype=np.uint8).reshape((H,W,3)).copy()
def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("--out",type=Path,required=True)
    parser.add_argument("--output-fps",type=int,choices=(20,30),default=20,help="Review frame cadence; 30 repeats source frames, not motion interpolation.")
    opt=parser.parse_args();out=opt.out.resolve()
    if out==MASTER.parent or MASTER.parent in out.parents:raise RuntimeError("Never write candidates under master")
    out.mkdir(parents=True,exist_ok=True)
    if digest(MASTER)!=EXPECTED:raise RuntimeError("R5 source SHA-256 mismatch")
    info=probe(MASTER,"-select_streams","v:0","-show_streams")["streams"][0]
    if (info["width"],info["height"],info["r_frame_rate"])!=(W,H,"20/1"):raise RuntimeError("source video contract differs")
    poster=cv2.imread(str(POSTER))
    if poster is None or poster.shape!=(H,W,3):raise RuntimeError("source poster mismatch")
    # Use full original-color template, not text or a guessed time range.
    old=poster[Y:Y+S,X:X+S].copy()
    rendered=cairosvg.svg2png(url=str(LOGO),output_width=512,output_height=512)
    rgba=cv2.imdecode(np.frombuffer(rendered,dtype=np.uint8),cv2.IMREAD_UNCHANGED)
    if rgba is None or rgba.shape[2]!=4:raise RuntimeError("new SVG must have transparent margins")
    yy,xx=np.where(rgba[:,:,3]>0);rgba=rgba[yy.min():yy.max()+1,xx.min():xx.max()+1]
    # The final logo is centered; only replace a confidently matching old logo.
    # Preserve the title, subtitle, shared slogan, GS footer and all other frames.
    scales=[.70,.75,.80,.85,.90,.95,1.0,1.05,1.10,1.15,1.20]
    templates=[]
    for scale in scales:
        side=round(S*scale)
        small=cv2.resize(old,(max(1,side//4),max(1,side//4)),interpolation=cv2.INTER_AREA)
        templates.append((side,small))
    def locate(frame):
        x0,y0,x1,y1=680,85,1240,540
        crop=cv2.resize(frame[y0:y1,x0:x1],((x1-x0)//4,(y1-y0)//4),interpolation=cv2.INTER_AREA)
        best=(-1,None)
        for side,templ in templates:
            if templ.shape[0]>crop.shape[0] or templ.shape[1]>crop.shape[1]:continue
            match=cv2.matchTemplate(crop,templ,cv2.TM_CCOEFF_NORMED)
            _,score,_,pt=cv2.minMaxLoc(match)
            if score>best[0]:best=(score,(x0+pt[0]*4,y0+pt[1]*4,side))
        if best[0]<.86:return None,best[0]
        x,y,side=best[1]
        # Refine translation with a full-resolution template around the candidate.
        tmpl=cv2.resize(old,(side,side),interpolation=cv2.INTER_LINEAR)
        left=max(0,x-8);top=max(0,y-8);right=min(W,x+side+8);bottom=min(H,y+side+8)
        roi=frame[top:bottom,left:right]
        if roi.shape[0]<side or roi.shape[1]<side:return None,best[0]
        result=cv2.matchTemplate(roi,tmpl,cv2.TM_CCOEFF_NORMED)
        _,score,_,pt=cv2.minMaxLoc(result)
        return ((left+pt[0],top+pt[1],side) if score>=.86 else None),score
    def replace(frame,box):
        x,y,side=box
        # Inpaint the old logo only, then alpha-composite the exact new vector.
        # The dark background in the rounded corners must be reviewed on the result.
        mask=np.zeros((H,W),np.uint8);mask[y:y+side,x:x+side]=255
        pad=12; l=max(0,x-pad);t=max(0,y-pad);r=min(W,x+side+pad);b=min(H,y+side+pad)
        local=frame[t:b,l:r];localmask=mask[t:b,l:r]
        # Only the rounded corners need reconstructed background; the interior is opaque.
        mark=cv2.resize(rgba,(side,side),interpolation=cv2.INTER_AREA)
        # Work on a small region to keep memory/time bounded.
        background=cv2.inpaint(local,localmask,3,cv2.INPAINT_TELEA)
        oldregion=background[y-t:y-t+side,x-l:x-l+side]
        alpha=mark[:,:,3:4].astype(np.float32)/255
        frame[y:y+side,x:x+side]=(mark[:,:,:3]*alpha+oldregion*(1-alpha)).round().astype(np.uint8)
        return frame
    box,confidence=locate(poster)
    if box is None or abs(box[0]-X)>8 or abs(box[1]-Y)>8 or abs(box[2]-S)>8:raise RuntimeError("poster template location failed")
    cv2.imwrite(str(out/"poster-candidate.png"),replace(poster.copy(),box))
    target=out/("intro-1.5-candidate-30fps.webm" if opt.output_fps==30 else "intro-1.5-candidate.webm")
    dec=subprocess.Popen(["ffmpeg","-v","error","-i",str(MASTER),"-map","0:v:0","-f","rawvideo","-pix_fmt","bgr24","-"],stdout=subprocess.PIPE)
    enc=subprocess.Popen(["ffmpeg","-v","error","-y","-f","rawvideo","-pix_fmt","bgr24","-s",f"{W}x{H}","-r",str(FPS),"-i","-","-i",str(MASTER),"-map","0:v:0","-map","1:a:0","-vf",f"fps={opt.output_fps}","-c:v","libvpx-vp9","-crf","20","-b:v","0","-deadline","good","-cpu-used","4","-pix_fmt","yuv420p","-c:a","copy",str(target)],stdin=subprocess.PIPE)
    frames=0;matched=[];unmatched=[];samples=[]
    try:
        while True:
            frame=read_exact(dec.stdout,W*H*3)
            if frame is None:break
            # This edition's own central logo occurs late. Do not edit the opening lineup.
            if frames>=int(7*FPS):
                match,score=locate(frame)
                if match is not None:
                    matched.append({"frame":frames,"time":frames/FPS,"box":match,"confidence":round(float(score),4)})
                    frame=replace(frame,match)
                else:unmatched.append(frames)
            if frames%20==0 or frames==288:samples.append((frames,cv2.resize(frame,(480,270))))
            enc.stdin.write(frame.tobytes());frames+=1
    finally:
        dec.stdout.close();enc.stdin.close()
        if dec.wait()!=0 or enc.wait()!=0:raise RuntimeError("video render failed")
    if not any(abs(item["frame"]-288)<=2 for item in matched):raise RuntimeError("known final poster frame not matched")
    before=audio_packets(MASTER);after=audio_packets(target)
    if before!=after:raise RuntimeError("original audio packets were not preserved")
    output=probe(target,"-select_streams","v:0","-count_frames","-show_streams")["streams"][0]
    expected_frames=frames*opt.output_fps//FPS
    if frames*opt.output_fps%FPS or int(output["nb_read_frames"])!=expected_frames or (output["width"],output["height"],output["r_frame_rate"])!=(W,H,f"{opt.output_fps}/1"):raise RuntimeError("output frame/size contract differs")
    source_duration=probe(MASTER,"-show_entries","format=duration")["format"]["duration"]
    duration=probe(target,"-show_entries","format=duration")["format"]["duration"]
    if abs(float(source_duration)-float(duration))>1/opt.output_fps:raise RuntimeError("output duration differs")
    if len(before)!=751:raise RuntimeError("unexpected approved audio packet count")
    tiles=[]
    for frame,tile in samples:
        cv2.putText(tile,f"{frame/FPS:.1f}s",(8,260),cv2.FONT_HERSHEY_SIMPLEX,.6,(255,255,255),1,cv2.LINE_AA);tiles.append(tile)
    while len(tiles)%4:tiles.append(np.zeros((270,480,3),np.uint8))
    cv2.imwrite(str(out/"contact-sheet.jpg"),np.vstack([np.hstack(tiles[i:i+4]) for i in range(0,len(tiles),4)]))
    report={"status":"review-only; not approved or integrated","source_sha256":digest(MASTER),"candidate_sha256":digest(target),"logo_sha256":digest(LOGO),"frames":expected_frames,"fps":opt.output_fps,"source_frames":frames,"source_fps":FPS,"duration":duration,"source_duration":source_duration,"cadence":"repeated source frames; not motion interpolation" if opt.output_fps!=FPS else "original source cadence","width":W,"height":H,"audio_packets_preserved":len(before),"matched":matched,"unmatched_after_7s":unmatched,"remaining":["Full playback review including transition continuity and rounded corners","Replace HELLENIKA mark in opening lineup only after verified frame tracking","Do not update master or build pins before approval"]}
    (out/"render-report.json").write_text(json.dumps(report,indent=2,ensure_ascii=False)+"\n",encoding="utf-8")
    print(f"Review candidate: {expected_frames} frames at {opt.output_fps} FPS, {len(matched)} verified source-frame logo detections, {len(before)} identical audio packets")
if __name__=="__main__":main()
