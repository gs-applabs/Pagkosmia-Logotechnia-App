"""Recover missing original text using public Wikisource and existing SHA256 pins.
Only exact matches are accepted; never overwrite historical packets or publish R260.
No authentication, private archive, or user action required. Unmatched rows remain open.
"""
import argparse
import hashlib
import itertools
import json
import re
import time
import unicodedata
import urllib.parse
import urllib.request
from pathlib import Path
from tools.recover_historical_text import assemble, require

ROOT=Path(__file__).resolve().parents[1]
SEED='data/recovered-history/source-overlays/barre-012-exact.json'
API='https://fr.wikisource.org/w/api.php'
PAGES={
    'lupin/barre.json':{i:f'La Barre-y-va/{i:02d}' for i in range(8,17)},
    'lupin/barnett.json':{1:'L’Agence Barnett et Cie/Chapitre I',2:'L’Agence Barnett et Cie/Chapitre II'},
}

def sha(text):
    return hashlib.sha256(text.encode('utf-8')).hexdigest()

def norm(text):
    return ' '.join(unicodedata.normalize('NFC',text).split())

def variants(text):
    raw=norm(text)
    if not raw:
        return set()
    a={raw,raw.replace('’',"'"),raw.replace("'",'’')}
    a|={re.sub(r'\s+([;:!?»])',r' \1',v) for v in a}
    a|={re.sub(r'«\s*','« ',v) for v in a}
    a|={v.replace('...', '…') for v in a}
    return a

def matching_text(parts,wanted):
    """Match only content already identified by an immutable historic SHA."""
    found={}
    for i in range(len(parts)):
        for end in range(i+1,min(i+5,len(parts))+1):
            for text in variants(' '.join(parts[i:end])):
                digest=sha(text)
                if digest in wanted:
                    found[digest]=text
    return found

def chapter_parts(html):
    from bs4 import BeautifulSoup
    soup=BeautifulSoup(html,'html.parser')
    for el in soup.select('script,style,sup.reference,.mw-editsection,.pagenum,.ws-pagenum,.noprint,.mw-references-wrap,table'):
        el.decompose()
    for el in soup.find_all('br'):
        el.replace_with('\n')
    parts=[]
    for el in soup.find_all(['p','h2','h3','h4']):
        if el.find_parent(['p','h2','h3','h4']):
            continue
        text=el.get_text('',strip=False)
        whole=norm(text)
        if whole:
            parts.append(whole)
        # Some pages combine short speeches in a paragraph; keep this
        # alternative segmentation available separately in fetch().
    split=[]
    for el in soup.find_all(['p','h2','h3','h4']):
        if el.find_parent(['p','h2','h3','h4']):
            continue
        split.extend(norm(s) for s in el.get_text('',strip=False).splitlines() if norm(s))
    return parts,split

def fetch(title):
    params=urllib.parse.urlencode({'action':'parse','page':title,'prop':'text|revid','format':'json','formatversion':'2','disableeditsection':'1'})
    req=urllib.request.Request(API+'?'+params,headers={'User-Agent':'GS-App-Labs-PGK historical-source-recovery/1.0 (https://github.com/gs-applabs/Pagkosmia-Logotechnia-App)'})
    with urllib.request.urlopen(req,timeout=30) as resp:
        obj=json.load(resp)['parse']
    return obj['text'],int(obj['revid'])

def pinned_missing(root):
    works,_=assemble(root)
    return {(name,row['id']):row for name,work in works.items() for row in work['rows'] if not row['sourceAvailable']}

def admit_seed(root,missing):
    obj=json.loads((root/SEED).read_text(encoding='utf-8'))
    recovered={}
    for row in obj['rows']:
        key=(row['work'],row['id'])
        require(key in missing and key not in recovered,'Seed scope mismatch')
        require(sha(row['originalText'])==row['sourceSha256']==missing[key]['sourceSha256'],'Seed hash mismatch')
        recovered[key]=row
    return recovered

def run(root,output,offline=False):
    root,output=root.resolve(),output.resolve()
    require(not output.exists() and not output.is_relative_to(root),'Use new output outside checkout')
    missing=pinned_missing(root)
    recovered=admit_seed(root,missing)
    failures=[]
    pages=[]
    if not offline:
        for work,chapters in PAGES.items():
            for chap,title in chapters.items():
                pending={k:v for k,v in missing.items() if k[0]==work and k[1].startswith(f'chapter-{chap:02d}') and k not in recovered}
                if not pending:
                    continue
                try:
                    html,rev=fetch(title)
                    wanted={v['sourceSha256'] for v in pending.values()}
                    parts,split=chapter_parts(html)
                    found=matching_text(parts,wanted)
                    found.update(matching_text(split,wanted))
                    source_url='https://fr.wikisource.org/w/index.php?'+urllib.parse.urlencode({'title':title,'oldid':rev})
                    for key,row in pending.items():
                        digest=row['sourceSha256']
                        if digest not in found:
                            continue
                        text=found[digest]
                        require(sha(text)==digest,'Recovered text hash mismatch')
                        recovered[key]={'work':key[0],'id':key[1],'sourceSha256':digest,'originalText':text,
                                        'sourceUrl':source_url,'sourceRevision':rev,
                                        'attribution':'Maurice Leblanc; Wikisource contributors',
                                        'license':'Public-domain original; Wikisource transcription CC BY-SA; see revision.'}
                    pages.append({'work':work,'chapter':chap,'sourceRevision':rev,
                                  'requested':len(pending),'matched':sum(k in recovered for k in pending)})
                except Exception as exc:
                    failures.append({'work':work,'chapter':chap,'error':str(exc)[:300]})
                time.sleep(1)
    output.mkdir(parents=True,exist_ok=False)
    overlay={'status':'exact-historical-source-overlay','canonicalAlignmentVerified':False,
             'rows':[recovered[key] for key in sorted(recovered)]}
    path=output/'source-overlay.json'
    path.write_text(json.dumps(overlay,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    read=json.loads(path.read_text(encoding='utf-8'))
    require(read==overlay,'Overlay readback mismatch')
    require(all(sha(x['originalText'])==x['sourceSha256']==missing[(x['work'],x['id'])]['sourceSha256'] for x in read['rows']),'Overlay hash readback failed')
    report={'missingBefore':len(missing),'exactRecovered':len(recovered),'unmatched':len(missing)-len(recovered),
            'byWork':{w:{'missingBefore':sum(k[0]==w for k in missing),'exactRecovered':sum(k[0]==w for k in recovered)} for w in PAGES},
            'pages':pages,'fetchFailures':failures,'overlaySha256':hashlib.sha256(path.read_bytes()).hexdigest(),
            'canonicalAlignmentVerified':False,'editorialCertification':False,'offline':offline}
    (output/'report.json').write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    return report

if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--root',type=Path,default=ROOT)
    p.add_argument('--output',type=Path,required=True)
    p.add_argument('--offline',action='store_true')
    a=p.parse_args()
    print(json.dumps(run(a.root,a.output,a.offline),ensure_ascii=False))
