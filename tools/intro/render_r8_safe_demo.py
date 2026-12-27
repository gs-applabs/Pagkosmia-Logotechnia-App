#!/usr/bin/env python3
"""20s R8 trial, safe corporate footer and independently animated final effects."""
import argparse, subprocess as sp, tempfile, hashlib, json, math
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops
W,H,TOP,FPS=1920,1080,972,30
PIN='735abe69ce69ca8a22a3f408bdc3698d4ff46d1d45403a46c4748241292ab78e'
def ff(*args): sp.run(['ffmpeg','-hide_banner','-loglevel','error','-y',*map(str,args)],check=True)
def probe(path,*args): return json.loads(sp.check_output(['ffprobe','-v','error',*args,'-of','json',str(path)]))
def hashes(path): return [p['data_hash'] for p in probe(path,'-select_streams','a:0','-show_packets','-show_data_hash','sha256','-show_entries','packet=data_hash')['packets']]
def digest(p): return hashlib.sha256(p.read_bytes()).hexdigest()
def render(demo,poster,logo,out):
 if digest(logo)!=PIN: raise ValueError('Canonical logo mismatch')
 if out.exists(): raise ValueError('New output path required')
 mark=Image.open(logo).convert('RGBA'); mark.thumbnail((238,74),Image.Resampling.LANCZOS)
 footer=Image.new('RGB',(W,H),(9,14,24)); fd=ImageDraw.Draw(footer)
 for y in range(TOP,H):
  a=(y-TOP)/(H-TOP); fd.line((0,y,W,y),fill=(int(15-6*a),int(21-7*a),int(32-8*a)))
 fd.line((96,TOP+1,W-96,TOP+1),fill=(42,48,66),width=1)
 footer.paste(mark,((W-mark.width)//2,TOP+(H-TOP-mark.height)//2),mark)
 # Reuse the actual R7 rendered product icon. No invented logo.
 icon=Image.open(poster).convert('RGBA').crop((823,247,1098,522))
 mask=Image.new('L',(1100,1100)); ImageDraw.Draw(mask).rounded_rectangle((0,0,1099,1099),radius=228,fill=255)
 icon.putalpha(mask.resize(icon.size,Image.Resampling.LANCZOS)); icon=icon.resize((282,282),Image.Resampling.LANCZOS)
 fonts=Path('/usr/share/fonts/truetype/dejavu'); titlefont=ImageFont.truetype(str(fonts/'DejaVuSerif.ttf'),70); subtitlefont=ImageFont.truetype(str(fonts/'DejaVuSans.ttf'),32)
 rng=np.random.default_rng(20261222); particles=rng.random((180,5)); y,x=np.mgrid[0:243,0:480]; X=x*4;Y=y*4
 def final_frame(i):
  t=i/FPS; phase=t*1.35; fade=min(1,(i+1)/12)
  bg=np.zeros((243,480,3),float); bg[:]=[9,10,23]
  for cx,cy,r,col in [(960+155*math.sin(phase),350+60*math.cos(phase*.9),570,[88,16,36]),(390+120*math.cos(phase*.8),680,580,[15,22,51]),(1430+150*math.sin(phase*.7),500,470,[64,10,34])]:
   bg+=np.exp(-((X-cx)**2+(Y-cy)**2)/(r*r))[:,:,None]*np.array(col)
  im=Image.fromarray(np.uint8(np.clip(bg,0,255)),'RGB').resize((960,486),Image.Resampling.BICUBIC)
  effects=Image.new('RGB',(960,486)); e=ImageDraw.Draw(effects);cx,cy=480,185
  for side in (-1,1):
   for j in range(13):
    pts=[]
    for k in range(76):
     u=k/75; xx=cx+side*(205+234*u); yy=250+36*math.sin(2.4*u+phase*1.3+side*.9+j*.085)+j*2.5+21*math.sin(4.2*u-phase*.8);pts.append((xx,yy))
    b=.43+.38*(.5+.5*math.sin(phase*1.7+j*.13));e.line(pts,fill=(int(221*b),int(165*b),int(90*b)),width=1)
  for j,(rx,ry,angle,velocity) in enumerate([(160,142,-.13,.77),(190,119,.36,-.63),(240,107,-.4,.48)]):
   def point(a):
    xx=rx*math.cos(a); yy=ry*math.sin(a); return(cx+xx*math.cos(angle)-yy*math.sin(angle),cy+xx*math.sin(angle)+yy*math.cos(angle))
   head=phase*velocity+j*2.35
   for k in range(110):
    a=head-1.6*(1-k/110); b=(k/110)**1.55;e.line((point(a),point(a+1.6/110)),fill=(int(246*b),int(184*b),int(93*b)),width=1+int(b*2))
   hx,hy=point(head);e.ellipse((hx-2,hy-2,hx+2,hy+2),fill=(255,225,172))
  for u,v,sz,vel,ph in particles:
   xx=(u*960+35*t*(vel-.4))%960;yy=(v*486-21*t*(.3+vel))%486;b=(.18+.82*(.5+.5*math.sin(t*(1+vel*4)+ph*6.28)))*(.4+.6*sz);rr=.5+sz
   e.ellipse((xx-rr,yy-rr,xx+rr,yy+rr),fill=(int(190*b),int(145*b),int(90*b)))
  im=ImageChops.add(im,effects.filter(ImageFilter.GaussianBlur(6)));im=ImageChops.add(im,effects).resize((W,TOP),Image.Resampling.BICUBIC)
  a=icon.copy();a.putalpha(a.getchannel('A').point(lambda p:int(p*fade)));im.paste(a,(819,229),a)
  draw=ImageDraw.Draw(im);draw.text((960,661),'Παγκόσμια Λογοτεχνία',font=titlefont,anchor='mm',fill=tuple(int(c*fade) for c in (255,245,226)));draw.text((960,749),'Κλασικά έργα από όλο τον κόσμο',font=subtitlefont,anchor='mm',fill=tuple(int(c*fade) for c in (223,188,132)))
  center=960+340*math.sin(phase*.9-1.1)
  for j in range(620):
   xx=650+j;b=math.exp(-((xx-center)/85)**2);draw.line((xx,709,xx+1,709),fill=(int(85+160*b),int(61+128*b),int(44+73*b)),width=2)
  if i<9: im=Image.blend(Image.new('RGB',(W,TOP),(9,14,24)),im,(i+1)/9)
  if i>=112: im=Image.blend(im,Image.new('RGB',(W,TOP),(9,14,24)),(i-111)/9)
  result=footer.copy();result.paste(im,(0,0));return result
 enc=['-an','-c:v','libx264','-preset','veryfast','-crf','19','-pix_fmt','yuv420p','-threads','4','-r','30','-video_track_timescale','15360']
 with tempfile.TemporaryDirectory(prefix='r8safe-') as tmp:
  d=Path(tmp);footer.save(d/'stage.png')
  ff('-threads','4','-i',demo,'-loop','1','-framerate','30','-i',d/'stage.png','-filter_complex_threads','2','-filter_complex','[0:v]trim=end_frame=480,setpts=PTS-STARTPTS,scale=1728:972[v];[1:v][v]overlay=96:0:shortest=1[o]','-map','[o]','-frames:v','480',*enc,d/'part1.mp4')
  p=sp.Popen(['ffmpeg','-hide_banner','-loglevel','error','-y','-f','rawvideo','-pix_fmt','rgb24','-s','1920x1080','-r','30','-i','-',*enc,str(d/'part2.mp4')],stdin=sp.PIPE)
  try:
   for i in range(120): p.stdin.write(final_frame(i).tobytes())
  finally: p.stdin.close()
  if p.wait()!=0: raise RuntimeError('Final effect render failed')
  (d/'list.txt').write_text("file 'part1.mp4'\nfile 'part2.mp4'\n")
  ff('-f','concat','-safe','0','-i',d/'list.txt','-i',demo,'-map','0:v:0','-map','1:a:0','-c','copy','-movflags','+faststart',out)
 v=probe(out,'-select_streams','v:0','-show_entries','stream=codec_name,width,height,r_frame_rate,nb_frames,duration')['streams'][0]
 assert (v['codec_name'],v['width'],v['height'],v['r_frame_rate'],v['nb_frames'],v['duration'])==('h264',1920,1080,'30/1','600','20.000000'),v
 audio=hashes(demo);assert audio==hashes(out)
 sp.run(['ffmpeg','-v','error','-xerror','-threads','3','-i',str(out),'-f','null','-'],check=True)
 print(json.dumps({'video':v,'identicalAACPackets':len(audio),'sha256':digest(out),'bytes':out.stat().st_size},indent=2))
if __name__=='__main__':
 p=argparse.ArgumentParser();p.add_argument('--demo',type=Path,required=True);p.add_argument('--poster',type=Path,required=True);p.add_argument('--logo',type=Path,required=True);p.add_argument('--out',type=Path,required=True);a=p.parse_args();render(a.demo,a.poster,a.logo,a.out)
