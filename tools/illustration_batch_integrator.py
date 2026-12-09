#!/usr/bin/env python3
"""PGK 0.8.0: transactional-style batch integrator of approved book illustrations.

This helper never generates art. All images require an explicit human/AI visual
review in manifest (approved:true), accurate anchor, and a local source file.
It does not build a ZIP, PDF, DOCX, or EPUB. Requires Pillow.

python illustration_batch_integrator.py --site /path/to/Source/site \
    --meta /path/to/current_editorial_dir --manifest candidates.json --round R35
"""
from __future__ import annotations
import argparse, copy, hashlib, io, json, re
from pathlib import Path
from PIL import Image, ImageChops


def load(p): return json.loads(Path(p).read_text(encoding='utf-8'))
def save_atomic(p,j):
    p=Path(p);p.parent.mkdir(parents=True,exist_ok=True)
    t=p.with_suffix(p.suffix+'.tmp')
    t.write_text(json.dumps(j,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    t.replace(p)

def sha(b): return hashlib.sha256(b).hexdigest()
def pixels_equal(a,b): return a.size==b.size and ImageChops.difference(a,b).getbbox() is None

def main():
    ap=argparse.ArgumentParser()
    ap.add_argument('--site',required=True,type=Path)
    ap.add_argument('--meta',required=True,type=Path)
    ap.add_argument('--manifest',required=True,type=Path)
    ap.add_argument('--round',required=True,help='R35, R36, ...')
    ap.add_argument('--check-only',action='store_true')
    arg=ap.parse_args()
    assert re.fullmatch(r'R\d{2,3}',arg.round), 'Invalid round'
    site,meta=arg.site,arg.meta
    ledger=load(meta/'PGK_0.8.0_ACTIVE_EDITORIAL_WORKING.json')
    plan=load(meta/'illustration-plan.json')
    delta=load(meta/'illustration-delta.json')
    queue_path=meta/'visual-r33-queue.json'
    queue=load(queue_path) if queue_path.exists() else None
    canon=load(site/'character-canon.json') if (site/'character-canon.json').exists() else None
    manifest=load(arg.manifest)
    assert len(ledger['changes'])==198, 'Editorial correction count changed unexpectedly; reconcile manually'
    assert len(plan['books'])==117, 'Library count drift; reconcile manually'
    assert not any(v.get('round')==arg.round for v in ledger.get('visualRounds',[])), 'Round already exists'
    jobs=[x for x in manifest.get('jobs',[]) if x.get('approved') is True]
    rejected=[{'work':x.get('work'), 'reason':'not approved'} for x in manifest.get('jobs',[]) if x.get('approved') is not True]
    if not jobs:
        print(json.dumps({'status':'no-approved-artworks','round':arg.round,'rejected':len(rejected)},ensure_ascii=False))
        return

    book_cache={};new_files=[];results=[];known_ids={x['newBlock']['id'] for x in delta['blockInsertions']}
    known_shas={x.get('assetSha256') for x in delta['blockInsertions'] if x.get('assetSha256')}
    known_assets={x['newBlock'].get('asset') for x in delta['blockInsertions']}
    plan_by_work={x['work']:x for x in plan['books']}
    # Replays previous visuals for clean R9 book sources; never loses existing artwork.
    prior_by_book={}
    for x in delta['blockInsertions']: prior_by_book.setdefault(x['work'],[]).append(x)

    for job in jobs:
        work=job['work']; anchor=job['anchor'];path=Path(job['source_png']);artid=job['block_id']
        if not re.fullmatch(r'v08-r\d+-[a-z0-9-]{8,100}',artid):raise ValueError('Invalid ID '+artid)
        if path.suffix.lower() not in ['.png','.jpg','.jpeg','.webp']:raise ValueError('Invalid image format '+str(path))
        if not path.is_file():raise FileNotFoundError(path)
        if work not in plan_by_work:raise ValueError('Unknown work '+work)
        if artid in known_ids:raise ValueError('Duplicate block id '+artid)
        asset='v08/'+artid+'.webp'
        if asset in known_assets:raise ValueError('Duplicate asset path '+asset)
        if job.get('scene_accuracy_reviewed') is not True:raise ValueError('Scene requires explicit visual review '+artid)
        if not job.get('caption'):raise ValueError('Caption required')
        # Fail closed: the review must describe this exact source file, not a prior rendition.
        review=job.get('layout_review') or {}
        if (review.get('sha256')!=sha(path.read_bytes())
            or review.get('single_narrative_scene') is not True
            or review.get('poster') is not False
            or review.get('collage') is not False
            or review.get('overlay_text') is not False):
            raise ValueError('Missing or rejected visual layout review '+artid)
        if not re.fullmatch(r'[0-9a-f]{64}',job.get('anchor_greek_sha256') or ''):
            raise ValueError('Missing verified Greek anchor hash '+artid)
        srcim=Image.open(path).convert('RGB')
        if min(srcim.size)<1000:raise ValueError('Image below print threshold '+str(srcim.size))
        if srcim.width/srcim.height>1.5 and not job.get('landscape_allowed',False):raise ValueError('Landscape must be approved')
        outbytes=io.BytesIO();srcim.save(outbytes,format='WEBP',lossless=True,method=4,exact=True)
        data=outbytes.getvalue();wim=Image.open(io.BytesIO(data)).convert('RGB')
        if not pixels_equal(srcim,wim):raise ValueError('WebP pixel mismatch')
        digest=sha(data)
        if digest in known_shas:raise ValueError('Exact duplicate asset content')
        known_shas.add(digest);known_ids.add(artid);known_assets.add(asset)
        if work not in book_cache:
            book=load(site/work)
            blocks=book['blocks'];existingids={b.get('id') for b in blocks}
            patch_by_work=[x for x in ledger['changes'] if x.get('work')==work]
            byid={b.get('id'):b for b in blocks}
            for p in patch_by_work:
                b=byid[p['blockId']]
                if b.get('el')!=p['after']:
                    if b.get('el')!=p['before']:raise RuntimeError('Editorial patch conflict at '+p['blockId'])
                    if sha(b['el'].encode())!=p['oldSha256']:raise RuntimeError('Editorial SHA conflict')
                    b['el']=p['after']
            for pre in prior_by_book.get(work,[]):
                newblock=pre['newBlock']
                if newblock['id'] in existingids: continue
                idx=next((i for i,b in enumerate(blocks) if b.get('id')==pre['afterBlockId']),None)
                if idx is None:raise RuntimeError('Missing prior-art anchor '+pre['afterBlockId'])
                blocks.insert(idx+1,copy.deepcopy(newblock));existingids.add(newblock['id'])
            before=[(b['id'],b.get('el'),b.get('en'),b.get('fr')) for b in blocks if b.get('kind')=='paragraph']
            book_cache[work]={'book':book,'paragraphs':before,'idset':existingids}
        cache=book_cache[work];book=cache['book'];blocks=book['blocks'];ids=cache['idset']
        if anchor not in ids:raise ValueError('Missing anchored paragraph: '+anchor)
        anchor_block=next(b for b in blocks if b.get('id')==anchor)
        if not anchor_block.get('el'):raise ValueError('Anchor must have real Greek text')
        if job.get('anchor_greek_sha256') and sha(anchor_block['el'].encode())!=job['anchor_greek_sha256']:
            raise RuntimeError('Anchor text changed: '+anchor)
        if artid in ids:raise ValueError('Book already has artwork '+artid)
        art={'id':artid,'kind':'art','asset':asset,'caption':job['caption'],
             'origin':job.get('origin','original-AI-engraving'),
             'artRole':job.get('art_role','narrative-scene'),
             'illustrationStatus':'provisional-editorial-review' if job.get('needs_final_review',True) else 'reviewed',
             'sceneEvidence':{'work':work,'anchorBlockIds':[anchor]},
             'visualCanonCharacters':job.get('canonical_characters',[]),
             'assetSha256':digest}
        if job.get('review_flags'):art['visualReviewFlags']=job['review_flags']
        at=next(i for i,b in enumerate(blocks) if b.get('id')==anchor)
        blocks.insert(at+1,art);ids.add(artid)
        delta['blockInsertions'].append({'work':work,'afterBlockId':anchor,'newBlock':art,'assetSha256':digest})
        pbook=plan_by_work[work];pbook['existingInteriorIllustrations']+=1
        pbook['additionalImagesNeeded']=max(0,pbook['additionalImagesNeeded']-1)
        pbook['sceneCandidates'].insert(0,{'afterBlockId':anchor,'asset':asset,'state':art['illustrationStatus']})
        plan['existingInteriorArtwork']+=1;plan['totalAdditionalNeeded']=max(0,plan['totalAdditionalNeeded']-1)
        plan['generatedAndIntegrated'].append({'work':work,'newAsset':'figures/'+asset,'blockId':artid,'afterBlockId':anchor})
        if queue is not None:
            for q in queue.get('jobs',[]):
                if q.get('work')==work and q.get('anchor')==anchor:
                    q['editorialQA'].update({'generated':True,'integrated':True,'actualImage':asset,'sha256':digest})
        new_files.append((site/'figures'/asset,data))
        results.append({'work':work,'afterBlockId':anchor,'asset':'figures/'+asset,'sha256':digest,'pixelExact':True,'dimensions':srcim.size,'sourceBytes':path.stat().st_size,'webpBytes':len(data),'visualCaveats':job.get('review_flags',[])})

    for work,c in book_cache.items():
        after=[(b['id'],b.get('el'),b.get('en'),b.get('fr')) for b in c['book']['blocks'] if b.get('kind')=='paragraph']
        if after!=c['paragraphs']:raise RuntimeError('Story paragraphs mutated in '+work)
        blocks=c['book']['blocks']
        if len({b.get('id') for b in blocks})!=len(blocks):raise RuntimeError('Duplicate book block id in '+work)
    if len(plan['generatedAndIntegrated'])!=len(delta['blockInsertions']):raise RuntimeError('Delta count drift')
    min_remaining=sum(max(0,5-b['existingInteriorIllustrations']) for b in plan['books'])
    ledger['visualRounds'].append({'round':arg.round,'date':manifest.get('date','2026-11-24'),
         'focus':'Batch illustration integration with strict editorial QA',
         'newIllustrationAssets':len(results),'works':sorted(book_cache),
         'newFiles':[r['asset'] for r in results], 'webpPixelIdentical':True,'noZipCreated':True})
    plan['lastVerified']=arg.round
    qa={'round':arg.round,'approvedAndIntegrated':len(results),'rejectedUnapproved':len(rejected),
        'works':sorted(book_cache),'images':results,'interiorArtworkNow':plan['existingInteriorArtwork'],
        'minimumFiveRemaining':min_remaining,'translationCorrectionsPreserved':len(ledger['changes']),
        'booksCount':len(plan['books']), 'noZipCreated':True}
    if arg.check_only:
        print(json.dumps({'status':'VALIDATED_NOT_WRITTEN',**qa},ensure_ascii=False,indent=2));return
    for path,data in new_files:
        path.parent.mkdir(parents=True,exist_ok=True)
        temp=path.with_suffix(path.suffix+'.tmp');temp.write_bytes(data);temp.replace(path)
    for work,c in book_cache.items():save_atomic(site/work,c['book'])
    for name,obj in [('illustration-plan.json',plan),('illustration-delta.json',delta),
          ('PGK_0.8.0_ACTIVE_EDITORIAL_WORKING.json',ledger),('visual-'+arg.round.lower()+'-audit.json',qa)]:
        save_atomic(meta/name,obj)
    if queue is not None:save_atomic(queue_path,queue)
    print(json.dumps({'status':'INTEGRATED',**qa},ensure_ascii=False,indent=2))

if __name__=='__main__':main()
