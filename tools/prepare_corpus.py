import argparse, json, hashlib, pathlib, collections, unicodedata
from PIL import Image, ImageChops, ImageStat
try:
 from .corpus_coverage import count_blocks
except ImportError:
 from corpus_coverage import count_blocks
p=argparse.ArgumentParser();p.add_argument('site',type=pathlib.Path);args=p.parse_args();root=args.site.resolve()
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def write(p,obj):p.write_text(json.dumps(obj,ensure_ascii=False,indent=2),encoding='utf-8')
def norm(s):return ''.join(c for c in unicodedata.normalize('NFD',s.casefold()) if not unicodedata.combining(c))
def exists(s):return bool(s) and (root/s).is_file()
def img(s):
 if not exists(s):return ''
 if not s.lower().endswith('.webp'):return s
 # Reuse verified visual siblings, preserving exact original WebP.
 with Image.open(root/s) as src:
  for ext in ('.png','.jpg','.jpeg'):
   sibling=(root/s).with_suffix(ext)
   if not sibling.exists():continue
   with Image.open(sibling) as old:
    if src.size!=old.size:continue
    if 'A' in src.getbands() and src.getchannel('A').getextrema()[0]<255 and 'A' not in old.getbands():continue
    diff=ImageChops.difference(src.convert('RGBA').resize((256,256),Image.Resampling.LANCZOS),old.convert('RGBA').resize((256,256),Image.Resampling.LANCZOS))
    stat=ImageStat.Stat(diff);mae=sum(stat.mean)/4;rmse=(sum(x*x for x in stat.rms)/4)**0.5
    if mae<1.5 and rmse<4:return sibling.relative_to(root).as_posix()
 # Otherwise lossless PNG.
 dest='wpf-art/'+s+'.png'; out=root/dest;out.parent.mkdir(parents=True,exist_ok=True)
 with Image.open(root/s) as im:
  im=im.convert('RGBA' if 'A' in im.getbands() else 'RGB'); 
  try:
   with Image.open(out) as check: assert im.tobytes()==check.tobytes(),s
  except (OSError,AssertionError):
   im.save(out,optimize=False,compress_level=1)
   with Image.open(out) as check: assert im.tobytes()==check.tobytes(),s
 return dest
index=[]; issues=[]; artmap={}; counts=collections.Counter(); source_hashes={}
for group,cat,author,series in [('cases','catalog.json','Άρθουρ Κόναν Ντόιλ','Σέρλοκ Χολμς'),('lupin','lupin/catalogue.json','Μορίς Λεμπλάν','Αρσέν Λουπέν'),('hugo','hugo/catalogue.json','Βίκτωρ Ουγκώ','Βίκτωρ Ουγκώ'),('verne','verne/catalogue.json','Ιούλιος Βερν','Ιούλιος Βερν'),('classics','classics/catalogue.json','','Κλασική λογοτεχνία')]:
 catalog=read(root/cat); volumes={v['id']:v for v in catalog.get('volumes',[])}
 for item in catalog['works']:
  path=group+'/'+item['id']+'.json'; data=read(root/path) if exists(path) else {}; blocks=data.get('blocks',[]); ids=[b.get('id') for b in blocks]; counts['catalogueEntries']+=1
  if data:counts['textFiles']+=1;source_hashes[path]=hashlib.sha256((root/path).read_bytes()).hexdigest()
  else:issues.append({'work':path,'issue':'catalogue record without text file'})
  if len(ids)!=len(set(ids)) or None in ids:issues.append({'work':path,'issue':'duplicate or missing block IDs'})
  langs=collections.Counter(k for b in blocks for k in ('fr','en','de','it','es','ru','el') if isinstance(b.get(k),str) and b[k].strip()); original=data.get('originalLanguage') or item.get('originalLanguage') or (max((k for k in langs if k!='el'),key=langs.get,default=''))
  if not original and group in ('lupin','hugo','verne'):original='fr'
  total, aligned, greek = count_blocks(blocks, original)
  counts['originalBlocks']+=total;counts['alignedGreekBlocks']+=aligned;counts['greekBlocks']+=greek;counts['headings']+=sum(b.get('kind')=='heading' for b in blocks)
  cover=data.get('cover') or item.get('cover') or volumes.get(item.get('volume'),{}).get('cover','');back=data.get('backCover') or item.get('backCover') or ''
  if not isinstance(back,str):back=''
  if not back and cover:
   c=pathlib.PurePosixPath(cover);back=str(c.with_name(c.stem+'-back'+c.suffix))
  for asset in [cover,back]:
   if exists(asset) and asset not in artmap:artmap[asset]=img(asset)
  for b in blocks:
   if b.get('kind') in ('art','figure') and isinstance(b.get('asset'),str):
    counts['artReferences']+=1;asset='figures/'+b['asset'];
    if exists(asset):
     if asset not in artmap:artmap[asset]=img(asset)
    else:issues.append({'work':path,'issue':'missing art','asset':asset})
  intro=data.get('intro') or item.get('intro') or []; intro=[x for x in intro if isinstance(x,str)] if isinstance(intro,list) else []
  if exists(cover):counts['entriesWithCover']+=1
  if exists(back):counts['entriesWithBackCoverImage']+=1
  synopsis=data.get('synopsis') or item.get('synopsis') or []; synopsis=[x for x in synopsis if isinstance(x,str)] if isinstance(synopsis,list) else []
  if len(intro)>=2:counts['entriesWithTwoIntroParagraphs']+=1
  downloads=data.get('downloads') or item.get('downloads') or []
  index.append(dict(Id=group+'/'+item['id'],Path=path if data else '',Title=data.get('title') or item['title'],Author=data.get('author') or item.get('author') or author,Series=series,Genre=data.get('genre') or item.get('genre') or ('Μυθιστόρημα' if item.get('novel') else 'Διήγημα'),OriginalTitle=data.get('originalTitle') or item.get('originalTitle') or item.get('enTitle',''),OriginalLanguage=original,Languages=sorted(langs),OriginalBlocks=total,GreekAligned=aligned,GreekBlocks=greek,Status=data.get('status') or item.get('status',''),Cover=artmap.get(cover,''),BackCover=artmap.get(back,''),Source=data.get('source') or item.get('source',''),SourceLabel=data.get('sourceLabel') or item.get('sourceLabel',''),Intro=intro,Synopsis=synopsis,Timeline=item.get('timeline',{}).get('sequence',0),Year=data.get('year') or item.get('year') or 0,SortKey=norm(data.get('title') or item['title']),Downloads=[x for x in downloads if isinstance(x,dict) and exists(x.get('path',''))]))
counts['uniqueArtworkFallbacks']=len(artmap);counts['existingExports']=sum(1 for f in (root/'books').glob('*') if f.is_file());counts['missingOriginalForGreekEntries']=sum(x['GreekBlocks']>0 and x['OriginalBlocks']==0 for x in index)
write(root/'wpf-index.json',{'Works':index,'Artwork':artmap});write(root/'wpf-inventory.json',{'Counts':dict(counts),'Issues':issues,'BookHashes':source_hashes,'Scope':'catalogue entries, counts based on actual nonempty aligned fields; not literary certification'});print(json.dumps(dict(counts),ensure_ascii=False));print('issues',len(issues),issues[:20])
