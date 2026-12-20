#!/usr/bin/env python3
"""Build a hash-bound review package from a TSV of human/model-reviewed Greek paragraphs.
Does not translate automatically or certify philology. Uses immutable seed, checks exact coverage,
replays in memory, and writes deterministic output. Python 3 standard library only.
"""
import argparse, hashlib, json, zipfile, re, copy
from pathlib import Path
H=lambda s:hashlib.sha256(s.encode('utf-8')).hexdigest()

def main():
 p=argparse.ArgumentParser(description=__doc__)
 p.add_argument('--seed',type=Path,required=True);p.add_argument('--seed-sha256',required=True)
 p.add_argument('--work',required=True);p.add_argument('--translations',type=Path,required=True)
 p.add_argument('--first',type=int,required=True);p.add_argument('--last',type=int,required=True)
 p.add_argument('--id',required=True);p.add_argument('--out',type=Path,required=True)
 p.add_argument('--next',required=True);a=p.parse_args()
 assert hashlib.file_digest(a.seed.open('rb'),'sha256').hexdigest()==a.seed_sha256,'Seed mismatch'
 with zipfile.ZipFile(a.seed) as z: work=json.loads(z.read(a.work))
 blocks=work['blocks']; rows={}; chapters={}; ch=0
 for b in blocks:
  m=re.search(r'-(\d+)$',b['id'])
  if b.get('level')==2: ch+=1
  if b.get('level')==1: ch=0
  if m and a.first<=int(m[1])<=a.last and b['kind']=='paragraph': rows[int(m[1])]=b;chapters[int(m[1])]=ch
  elif m and a.first<=int(m[1])<=a.last and b['kind'] not in ('heading','image'): raise ValueError(f'Unrecognized block {b["id"]}: {b["kind"]}')
 tr={}
 for line in a.translations.read_text(encoding='utf-8').splitlines():
  if not line.strip():continue
  k,v=line.split('\t',1);k=int(k);assert k not in tr and v.strip(),f'Duplicate/empty {k}';tr[k]=v
 assert rows.keys()==tr.keys(),f'Missing {rows.keys()-tr.keys()}, extra {tr.keys()-rows.keys()}'
 edits=[];stats={}
 for k,b in rows.items():
  new=tr[k];s=stats.setdefault(chapters[k],dict(chapter=chapters[k],rows=0,changed=0,sourceWords=0,greekWords=0));s['rows']+=1;s['sourceWords']+=len(b['fr'].split());s['greekWords']+=len(new.split())
  if new!=b['el']:
   s['changed']+=1;edits.append(dict(work=a.work,id=b['id'],sourceSha256=H(b['fr']),beforeGreekSha256=H(b['el']),afterGreekSha256=H(new),after=new))
 package=dict(schemaVersion=1,id=a.id,baseArchiveSha256=a.seed_sha256,edits=edits)
 replay=copy.deepcopy(work);byid={b['id']:b for b in replay['blocks']};checks=0
 for e in edits:
  b=byid[e['id']];assert H(b['fr'])==e['sourceSha256'];assert H(b['el'])==e['beforeGreekSha256'];b['el']=e['after'];assert H(b['el'])==e['afterGreekSha256'];checks+=3
 for old,new in zip(blocks,replay['blocks'],strict=True):
  assert {k:v for k,v in old.items() if k!='el'}=={k:v for k,v in new.items() if k!='el'}
  if old['id'] not in {e['id'] for e in edits}:assert old.get('el')==new.get('el')
 a.out.mkdir(parents=True,exist_ok=True)
 raw=json.dumps(package,ensure_ascii=False,indent=2)+'\n';(a.out/(a.id+'.json')).write_text(raw,encoding='utf-8')
 audit=dict(rowsReviewed=len(rows),rowsChanged=len(edits),packageSha256=H(raw),chapterStats=list(stats.values()),greekWordsInReviewedRows=sum(s['greekWords'] for s in stats.values()),sourceWords=sum(s['sourceWords'] for s in stats.values()),localExactHashChecks=checks,seedSha256=a.seed_sha256,localPackageReplay=True,metadataBlocksChecked=len(blocks),externalWitnessCollation=False,fullArchiveReplayInCurrentSession=False,windowsSyncVerified=False,productionIntegrated=False,canonicalCredit=0,next=a.next)
 (a.out/(a.id.split('-')[0]+'-audit.json')).write_text(json.dumps(audit,ensure_ascii=False,indent=2)+'\n',encoding='utf-8');print(json.dumps(audit,ensure_ascii=False,indent=2))
if __name__=='__main__':main()
