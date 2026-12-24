#!/usr/bin/env python3
"""Offline R4 candidate renderer. Requires reviewed/pinned source images.
Never writes to the installed corpus; never marks a candidate as certified.
Existing approved front image is copied byte-for-byte, not re-rendered.
"""
import argparse
import hashlib
import io
import json
import unicodedata
from pathlib import Path, PurePosixPath
from PIL import Image, ImageDraw, ImageFont, ImageOps

W,H=1748,2480
S=W/420
GOLD='#C7A46A'; INK='#F5EDDB'; MUTED='#D5C7AB'; BG='#391B29'; DARK='#29131F'
FRONT_SHA='60c5cd0b16b459d9435c152ba411086db1a0ef5e22d4f702db7ad7dcf0b389ad'
FANTINE='hugo/miserables-1.json'

def sha(raw): return hashlib.sha256(raw).hexdigest()
def require(ok,message):
    if not ok: raise ValueError(message)
def px(x): return round(x*S)
def upper_title(text):
    if any("\u0370"<=c<="\u03ff" or "\u1f00"<=c<="\u1fff" for c in text):
        return unicodedata.normalize("NFC", "".join(c for c in unicodedata.normalize("NFD",text) if unicodedata.category(c)!="Mn").upper())
    return text.upper()
def checked(root,rec):
    require(isinstance(rec,dict) and rec.get('reviewed') is True and str(rec.get('provenance','')).strip(),'source review and provenance required')
    name=rec['file']; rel=PurePosixPath(name)
    require(not rel.is_absolute() and '..' not in rel.parts and '\\' not in name and ':' not in name,'unsafe source path')
    path=root.joinpath(*rel.parts)
    require(path.is_file() and path.resolve().is_relative_to(root.resolve()) and not path.is_symlink(),'outside/missing source')
    require(path.stat().st_size<=32*1024*1024,'source too large')
    data=path.read_bytes(); require(sha(data)==rec['sha256'],'source hash differs')
    with Image.open(io.BytesIO(data)) as im:
        require(im.format in ('PNG','JPEG','WEBP') and getattr(im,'n_frames',1)==1 and 0<im.width*im.height<=24_000_000,'not a bounded static image')
        im.load(); result=im.convert('RGB')
    if 'crop' in rec:
        box=rec['crop']; require(isinstance(box,list) and len(box)==4 and all(type(n) is int for n in box),'invalid crop')
        x,y,X,Y=box; require(0<=x<X<=result.width and 0<=y<Y<=result.height,'crop outside source')
        result=result.crop(box)
    return data,result

def approved_template(path):
    raw=path.read_bytes(); require(sha(raw)==FRONT_SHA,'approved Fantine front differs')
    with Image.open(io.BytesIO(raw)) as im:
        require(im.size==(W,H) and im.format=='PNG' and getattr(im,'n_frames',1)==1,'wrong approved template')
        return raw,im.convert('RGB')

class Layout:
    def __init__(self,template,regular,bold):
        self.template=template; self.regular=regular; self.bold=bold
    def font(self,size,bold=False): return ImageFont.truetype(str(self.bold if bold else self.regular),px(size))
    def common(self):
        # Exact header, borders, brand/footer pixels from the owner-approved
        # artwork. Clear only the old book-specific inner rectangle.
        im=self.template.copy(); d=ImageDraw.Draw(im)
        d.rectangle((px(24),px(110),px(396),px(523)),fill=BG)
        return im,d
    def lines(self,d,text,f,width):
        result=[]; line=''
        for word in text.split():
            require(d.textlength(word,font=f)<=px(width),'unbreakable text exceeds column')
            candidate=(line+' '+word).strip()
            if line and d.textlength(candidate,font=f)>px(width): result.append(line);line=word
            else: line=candidate
        if line:result.append(line)
        return result
    def centered(self,d,text,y,h,width,size,minimum,color=INK,bold=False):
        require(text.strip(),'missing title/author')
        while size+1e-8>=minimum:
            f=self.font(size,bold)
            try: lines=self.lines(d,text,f,width)
            except ValueError: size-=.25;continue
            step=px(size*1.35)
            if len(lines)*step<=px(h):break
            size-=.25
        else: raise ValueError('title or author overflows; manual editorial review required')
        top=px(y)+(px(h)-len(lines)*step)//2
        for i,line in enumerate(lines): d.text((W//2,top+i*step),line,font=f,fill=color,anchor='mt')
    def art(self,im,d,img,x,y,w,h):
        d.rectangle((px(x),px(y),px(x+w),px(y+h)),fill=DARK,outline=GOLD,width=max(1,px(.62)))
        margin=px(.8); art=ImageOps.contain(img,(px(w)-2*margin,px(h)-2*margin),Image.Resampling.LANCZOS)
        im.paste(art,(px(x)+(px(w)-art.width)//2,px(y)+(px(h)-art.height)//2))
    def fixed_line(self,d,text,y,size,minimum,color=INK,bold=False,sans=False):
        require(bool(text.strip()),'empty title field')
        while size+1e-8>=minimum:
            f=ImageFont.truetype("DejaVuSans.ttf",px(size)) if sans else self.font(size,bold)
            if d.textlength(text,font=f)<=px(346.2162):
                d.text((W//2,px(y)),text,font=f,fill=color,anchor='mt')
                return True
            size-=.25
        return False

    def front(self,work,art,caption):
        im,d=self.common()
        parts=work.get('frontLayout')
        if parts:
            require(parts.get('mainTitle') and parts.get('subtitle') and parts.get('editionLine'),'incomplete series metadata')
            require(parts['mainTitle']+' — '+parts['subtitle']==work['title'],'series title does not match canonical work')
            require(self.fixed_line(d,work['author'],144,17,13,GOLD),'author exceeds slot')
            require(self.fixed_line(d,upper_title(parts['mainTitle']),195,32,22,INK,True),'series main title exceeds slot')
            subtitle=upper_title(parts['subtitle'])
            if not self.fixed_line(d,subtitle,241,20,16,INK,True):
                self.centered(d,subtitle,237,42,346.2162,18,14,INK,True)
            require(self.fixed_line(d,parts['editionLine'],280,10,9,MUTED,sans=True),'edition line exceeds slot')
        else:
            self.centered(d,work['author'],131,45,346.2,17,13,GOLD)
            self.centered(d,upper_title(work['title']),181,117,346.2,27,19,INK,True)
        self.art(im,d,art,36.8919,303.6486,346.2162,187.2973)
        if caption: self.centered(d,caption,495,25,346.2,8,7,MUTED)
        return im
    def back(self,work,portrait):
        im,d=self.common()
        self.centered(d,upper_title(work['title']),114,34,340.5,16,12,INK,True)
        # Portrait only on back; absence collapses the portrait area.
        if portrait is not None:
            self.art(im,d,portrait,169,150,82,96)
            self.centered(d,upper_title(work['author']),248,29,340.5,12,10,GOLD)
            y=282
        else:
            self.centered(d,upper_title(work['author']),151,30,340.5,12,10,GOLD)
            y=192
        paras=work['synopsis']; require(len(paras)==2 and all(p.strip() for p in paras),'two synopsis paragraphs required')
        # Never silently crop/truncate text. At 148 mm width, 9.5 layout
        # units are ~9.56 physical pt; use a fixed floor.
        for size in (10.75,10.5,10.25,10,9.75,9.5):
            f=self.font(size); step=px(size*1.36)
            try: rows=[self.lines(d,p,f,329.1892) for p in paras]
            except ValueError: continue
            if sum(map(len,rows))*step+px(9)<=px(521-y):break
        else: raise ValueError('synopsis overflows at 9.5pt; manual edit required')
        top=px(y)
        for i,ls in enumerate(rows):
            for line in ls:
                d.text((px(45.4054),top),line,font=f,fill=INK,anchor='lt');top+=step
            if i==0: top+=px(9)
        require(top<=px(521),'back text overflow')
        return im

def render(plan,review,assets,template,out,regular,bold):
    require(not out.exists(),'output must be new')
    raw,base=approved_template(template); layout=Layout(base,regular,bold)
    works=plan['works']; ids=[w['work'] for w in works];require(len(ids)==len(set(ids)),'duplicate work')
    require(set(review.get('works',{}))<=set(ids),'unknown work review')
    require(set(review.get('authors',{}))<=set(w['author'] for w in works),'unknown author review')
    out.mkdir(parents=True,exist_ok=False)
    results=[]; portraits={}
    for author,rec in review.get('authors',{}).items():
        # Explicit human-reviewed attribution and provenance; a filename is
        # not enough. Missing review stays pending, not an accepted absence.
        require(rec.get('author')==author,'portrait author mismatch')
        if rec.get('absenceReviewed') is True:
            require(str(rec.get('provenance','')).strip(),'absence evidence required'); portraits[author]=None
        else: portraits[author]=checked(assets,rec)[1]
    for w in works:
        key=w['work']; rec=review.get('works',{}).get(key,{})
        report={'work':key,'author':w['author'],'front':'pending-source-review','back':'pending-portrait-review','certified':False}
        slug=key.removesuffix('.json').replace('/','--'); require(slug and all(c.isalnum() or c in '-_' for c in slug),'unsafe work ID')
        if key==FANTINE:
            target=out/(slug+'-front.png');target.write_bytes(raw);report['front']='approved-sample-preserved';report['frontSha256']=sha(raw);report['visualStyle']='approved-fantine-reference'
        elif 'illustration' in rec:
            _,art=checked(assets,rec['illustration'])
            style=rec.get('visualStyle','legacy-illustration-study')
            require(style in ('legacy-illustration-study','fantine-r4-candidate'),'unknown review style')
            if style=='fantine-r4-candidate':
                require(1.6<=art.width/art.height<=2.1,'Fantine R4 landscape illustration required')
            face=layout.front(w,art,rec.get('caption',''))
            target=out/(slug+'-front.png');face.save(target,dpi=(300,300));report['front']='rendered-review';report['frontSha256']=sha(target.read_bytes());report['visualStyle']=style
            report['styleAccepted']=False
        if w['author'] in portraits:
            face=layout.back(w,portraits[w['author']]);target=out/(slug+'-back.png');face.save(target,dpi=(300,300))
            report['back']='rendered-review' if portraits[w['author']] is not None else 'rendered-reviewed-absence';report['backSha256']=sha(target.read_bytes())
        results.append(report)
    result={'scope':'candidate only, no production or independent certification','works':results,'count':len(results)}
    (out/'render-report.json').write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    return result

if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    for name in ('plan','review','assets','template','out','regular','bold'):p.add_argument('--'+name,required=True,type=Path)
    a=p.parse_args(); r=render(json.loads(a.plan.read_bytes()),json.loads(a.review.read_bytes()),a.assets,a.template,a.out,a.regular,a.bold)
    print(json.dumps({'count':r['count'],'fronts':sum('frontSha256' in x for x in r['works']),'backs':sum('backSha256' in x for x in r['works']),'certified':0}))
