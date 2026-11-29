#!/usr/bin/env python3
from pathlib import Path
from collections import Counter
import json,hashlib,zipfile,sys,re
site=Path(sys.argv[1]); audit={"catalogues":{},"status_counts":{},"translated_items":0,"total_download_links":0,"missing_files":[],"malformed_formats":[],"missing_covers":[],"json_parse_errors":[],"files":0,"books":{},"not_editorially_certified":True}
statuses=Counter(); downloads=set()
for cat in ['catalog.json','hugo/catalogue.json','lupin/catalogue.json','verne/catalogue.json','classics/catalogue.json']:
 data=json.loads((site/cat).read_text(encoding='utf8'));items=data['works']; count=0
 for it in items:
  status=it.get('status','unknown')
  if status in ('edited','draft','in-progress','draft-complete'):
   count+=1; statuses[status]+=1
  cover=it.get('cover')
  if cover and not (site/cover).is_file():audit['missing_covers'].append((cat,it.get('id'),cover))
  for f in it.get('downloads',[]):
   path=f.get('path')
   if path:
    downloads.add(path)
    if not (site/path).is_file():audit['missing_files'].append((cat,it.get('id'),path))
 audit['catalogues'][cat]={'items':len(items),'translated_records':count}
for f in site.rglob('*.json'):
 if any(v.startswith('.') for v in f.relative_to(site).parts):continue
 try:json.loads(f.read_text(encoding='utf8'))
 except Exception as e:audit['json_parse_errors'].append([f.relative_to(site).as_posix(),str(e)])
for p in sorted(downloads):
 f=site/p
 if not f.exists():continue
 if f.suffix in ('.docx','.epub'):
  try:
   with zipfile.ZipFile(f) as z:
    bad=z.testzip()
    if bad:audit['malformed_formats'].append([p,bad])
  except Exception as e:audit['malformed_formats'].append([p,str(e)])
 elif f.suffix=='.pdf':
  if f.open('rb').read(5)!=b'%PDF-':audit['malformed_formats'].append([p,'PDF header missing'])
 else:audit['malformed_formats'].append([p,'unknown extension'])
audit['files']=sum(1 for p in site.rglob('*') if p.is_file() and not any(v.startswith('.') for v in p.relative_to(site).parts))
audit['total_download_links']=sum(len(json.loads((site/cat).read_text())['works'][i].get('downloads',[])) for cat in audit['catalogues'] for i in range(audit['catalogues'][cat]['items']))
audit['unique_download_files']=len(downloads)
audit['status_counts']=dict(statuses)
audit['translated_items']=sum(statuses.values())
audit['status_declaration_caveat']='edited means earlier tag, not full human verification'
audit['overall_file_integrity']=not audit['missing_files'] and not audit['malformed_formats'] and not audit['json_parse_errors'] and not audit['missing_covers']
print(json.dumps(audit,ensure_ascii=False,indent=2))
if not audit['overall_file_integrity']:sys.exit(2)
