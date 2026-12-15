#!/usr/bin/env python3
"""Import reviewed PGK covers into a NEW corpus; default is read-only planning."""
import argparse, hashlib, io, json, shutil, tempfile, zipfile
from pathlib import Path, PurePosixPath
from PIL import Image

def digest(data): return hashlib.sha256(data).hexdigest()
def read(path): return json.loads(path.read_text(encoding='utf-8-sig'))
def safe(s):
    p=PurePosixPath(s)
    if not s or p.is_absolute() or '..' in p.parts or '\\' in s or ':' in s: raise ValueError(f'Unsafe path: {s}')
    return p.as_posix()
def run(root, bundle, approved, output=None):
    root=Path(root).resolve(); approved=set(approved)
    plans=[]; changes={}; payload={}; skipped=[]
    with zipfile.ZipFile(bundle) as z:
        names=z.namelist()
        if len(names)!=len(set(names)): raise ValueError('Duplicate ZIP member')
        manifest=json.loads(z.read('manifest.json'))
        assets={a['path']:a for a in manifest['assets']}
        if len(assets)!=len(manifest['assets']): raise ValueError('Duplicate asset')
        seen=set()
        for path,a in assets.items():
            safe(path)
            if not path.startswith('covers/') or not path.endswith('.webp') or a['role'] not in ('frontcover','backcover'): raise ValueError('Unexpected role/path')
            raw=z.read(path); sha=digest(raw)
            if sha!=a['sha256'] or len(raw)!=a['bytes'] or sha in seen: raise ValueError('Asset integrity '+path)
            seen.add(sha)
            with Image.open(io.BytesIO(raw)) as im:
                im.load()
                if im.format!='WEBP' or im.size!=(1748,2480): raise ValueError('Invalid A5 WebP '+path)
            payload[path]=raw
        catalog_paths={'cases':'catalog.json','lupin':'lupin/catalogue.json','hugo':'hugo/catalogue.json','verne':'verne/catalogue.json','classics':'classics/catalogue.json'}
        catalogs={}; mappings={}
        for recs,field,role in [(manifest['frontcover_records'],'cover','frontcover'),(manifest['backcover_records'],'backCover','backcover')]:
            for r in recs:
                work=safe(r['work']); path=safe(r['path'] if field=='cover' else r['back_cover']); group=work.split('/')[0]
                key=(work,field)
                if key in mappings or path not in assets or assets[path]['role']!=role or group not in catalog_paths: raise ValueError('Invalid mapping '+work)
                mappings[key]=path
                if field=='backCover':
                    syn=r['synopsis']
                    if len(syn)!=2 or not all(isinstance(s,str) and s.strip() for s in syn): raise ValueError('Invalid synopsis '+work)
                if work not in approved: skipped.append([work,field,'not approved']);continue
                if not (root/work).is_file(): skipped.append([work,field,'no text file']);continue
                book=changes.get(work) or read(root/work)
                if not any(b.get('kind')=='paragraph' and isinstance(b.get('el'),str) and b['el'].strip() for b in book.get('blocks',[])): skipped.append([work,field,'no Greek prose']);continue
                if group not in catalogs: catalogs[group]=read(root/catalog_paths[group])
                cat=catalogs[group]; ident=PurePosixPath(work).stem
                matches=[x for x in cat['works'] if x['id']==ident]
                if len(matches)!=1: raise ValueError('Catalogue mismatch '+work)
                item=matches[0]; vols={x['id']:x for x in cat.get('volumes',[])}
                current=book.get(field) or item.get(field)
                if field=='cover': current=current or vols.get(item.get('volume'),{}).get('cover')
                if field=='backCover' and not current:
                    front=book.get('cover') or item.get('cover') or vols.get(item.get('volume'),{}).get('cover')
                    if front:
                        f=PurePosixPath(safe(front)); sibling=str(f.with_name(f.stem+'-back'+f.suffix))
                        if (root/sibling).is_file(): current=sibling
                if current: skipped.append([work,field,'existing metadata preserved']);continue
                if (root/path).exists() and digest((root/path).read_bytes())!=assets[path]['sha256']: skipped.append([work,field,'asset path conflict']);continue
                if field=='backCover' and book.get('backCoverSynopsis') and book['backCoverSynopsis']!=syn: skipped.append([work,field,'existing synopsis conflict']);continue
                book[field]=path
                if field=='backCover': book.setdefault('backCoverSynopsis',syn)
                changes[work]=book;plans.append([work,field,path])
        if set(mappings.values())!=set(assets): raise ValueError('Unmapped assets')
        if approved-set(w for w,_ in mappings): raise ValueError('Unknown approved work')
    report={'assets_verified':len(assets),'planned':plans,'skipped':skipped,'written':False,'scope':'Candidates only; editorial approval separate; no interior artwork or export regeneration'}
    if output is not None:
        output=Path(output).resolve()
        if output.exists() or output==root or root in output.parents or output in root.parents: raise ValueError('Output must be a new independent directory')
        output.parent.mkdir(parents=True,exist_ok=True)
        with tempfile.TemporaryDirectory(dir=output.parent) as tmp:
            stage=Path(tmp)/'corpus'; shutil.copytree(root,stage)
            for work,book in changes.items():
                original=read(root/work)
                if original.get('blocks')!=book.get('blocks'): raise ValueError('Translation mutation '+work)
                (stage/work).write_text(json.dumps(book,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
            for _,_,path in plans:
                dest=stage/path;dest.parent.mkdir(parents=True,exist_ok=True)
                if not dest.exists(): dest.write_bytes(payload[path])
            stage.rename(output)
        report['written']=True
    return report

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('corpus');p.add_argument('bundle');p.add_argument('--approved');p.add_argument('--output');a=p.parse_args()
    if a.output and not a.approved: p.error('--output requires explicit --approved JSON list')
    approved=read(Path(a.approved)) if a.approved else []
    if not isinstance(approved,list) or not all(isinstance(x,str) for x in approved): p.error('--approved must be JSON string array')
    print(json.dumps(run(a.corpus,a.bundle,approved,a.output),ensure_ascii=False,indent=2))
