"""Validate and apply cumulative Greek translation deltas; no app build required.

Default: reads only changed books, catalogues and indexes from a pinned text archive.
--publish: materializes full offline data plus text-only zip at a publication milestone.
No external translators, no overwriting existing Greek paragraphs, no source changes.
"""
import argparse
import hashlib
import json
from pathlib import Path, PurePosixPath
import zipfile


def require(ok, message):
    if not ok:
        raise ValueError(message)


def digest(data):
    return hashlib.sha256(data).hexdigest()


def dump(obj):
    return (json.dumps(obj, ensure_ascii=False, indent=2) + '\n').encode('utf-8')


def safe_name(name):
    p = PurePosixPath(name)
    require(not p.is_absolute() and '..' not in p.parts and '\\' not in name, f'Unsafe path: {name}')
    return name


def apply(z, pinned, patches, check_expected=True, *, initial_changed=None, initial_revision=None):
    """Return changed files and exact counts; source bytes checked before first access."""
    files = pinned['files']
    require((initial_changed is None) == (initial_revision is None), 'Incomplete replay state')
    changed = dict(initial_changed or {})
    def read(name):
        safe_name(name)
        if name in changed:
            return json.loads(changed[name])
        raw = z.read(name)
        require(name in files and digest(raw) == files[name], f'Base hash mismatch: {name}')
        return json.loads(raw)
    rev = initial_revision if initial_revision is not None else pinned['corpus']
    n = 0
    for p in patches:
        require(p['baseRevision'] == rev, f'Unexpected patch parent: {p["revision"]}')
        rev = p['revision']
        name = safe_name(p['work'])
        require(name.count('/') == 1 and name.endswith('.json') and name in files, 'Invalid work path')
        catalog = name.split('/')[0] + '/catalogue.json'
        d = read(name)
        by_id = {b['id']: b for b in d['blocks']}
        require(len(by_id) == len(d['blocks']), 'Duplicate source IDs')
        index = read('wpf-index.json')
        w = next(x for x in index['Works'] if x['Path'] == name)
        lang = w['OriginalLanguage']
        seen = set()
        for c in p['changes']:
            bid = c['id']
            require(bid not in seen and bid in by_id, f'Duplicate or unknown ID: {bid}')
            seen.add(bid)
            b = by_id[bid]
            require(not (b.get('el') or '').strip(), f'Existing Greek text: {bid}')
            require(isinstance(b.get(lang), str) and b[lang].strip(), f'Missing original: {bid}')
            require(digest(b[lang].encode()) == c['source_sha256'], f'Original mismatch: {bid}')
            require(isinstance(c['el'], str) and c['el'].strip(), f'Empty Greek text: {bid}')
            b['el'] = c['el']
        require(bool(seen), 'Empty patch')
        aligned = sum(bool((b.get(lang) or '').strip()) and bool((b.get('el') or '').strip()) for b in d['blocks'])
        total = sum(bool((b.get(lang) or '').strip()) for b in d['blocks'])
        greek = sum(bool((b.get('el') or '').strip()) for b in d['blocks'])
        next_id = next((b['id'] for b in d['blocks'] if (b.get(lang) or '').strip() and not (b.get('el') or '').strip()), None)
        require(aligned == w['GreekAligned'] + len(seen) and greek == w['GreekBlocks'] + len(seen), 'Unexpected Greek count')
        require(total == w['OriginalBlocks'], 'Unexpected original count')
        progress = p['progress']
        require(progress['round']==rev and progress['translatedSourceBlocks']==aligned and progress['totalSourceBlocks']==total and progress['remainingSourceBlocks']==total-aligned and progress['nextUntranslatedId']==next_id, 'Progress mismatch')
        d['translationProgress'] = progress
        d['editorialNote'] = p['editorialNote']
        if next_id is None:
            d['status'] = 'draft-complete'
        elif d.get('status') == 'source':
            d['status'] = 'in-progress'
        c = read(catalog)
        cw = next(x for x in c['works'] if x['id'] == d['id'])
        cw['translationProgress'] = progress
        w['GreekAligned'], w['GreekBlocks'] = aligned, greek
        if 'el' not in w['Languages']:
            w['Languages'].insert(0, 'el')
        if next_id is None:
            cw['status'] = w['Status'] = 'draft-complete'
        else:
            if cw.get('status') == 'source':
                cw['status'] = 'in-progress'
            if w.get('Status') == 'source':
                w['Status'] = 'in-progress'
        a = read('wpf-inventory.json')
        a['Counts']['alignedGreekBlocks'] += len(seen)
        a['Counts']['greekBlocks'] += len(seen)
        require(sum(x['GreekAligned'] for x in index['Works']) == a['Counts']['alignedGreekBlocks'], 'Index/inventory aligned mismatch')
        require(sum(x['OriginalBlocks'] for x in index['Works']) == a['Counts']['originalBlocks'], 'Index/inventory source mismatch')
        changed[name] = dump(d)
        a['BookHashes'][name] = digest(changed[name])
        changed[catalog] = dump(c)
        changed['wpf-index.json'] = dump(index)
        changed['wpf-inventory.json'] = dump(a)
        touched = [name, catalog, 'wpf-index.json', 'wpf-inventory.json']
        if check_expected:
            require({k:digest(changed[k]) for k in touched} == p['expectedFiles'], f'Unexpected patch result: {rev}')
        n += len(seen)
        print(f'PASS {rev}: {len(seen)} new Greek blocks; {aligned}/{total} in {name}')
    return changed, rev, n


def publish(base, pinned, changed, rev, out):
    """Run only at a milestone; verify every original member and new archive."""
    out.mkdir(parents=True, exist_ok=True)
    require(digest(base.read_bytes()) == pinned['sha256'], 'Full base archive mismatch')
    data = out / f'PGK-{rev}-data.zip'
    text = out / f'PGK-{rev}-translations.zip'
    hashes, texts = {}, {}
    with zipfile.ZipFile(base) as z, zipfile.ZipFile(data,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as dst, zipfile.ZipFile(text,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as txt:
        require(set(z.namelist()) == set(pinned['files']), 'Base file set mismatch')
        for name in sorted(pinned['files']):
            safe_name(name)
            raw = z.read(name)
            require(digest(raw) == pinned['files'][name], f'Base hash mismatch: {name}')
            raw = changed.get(name,raw)
            dst.writestr(name,raw)
            hashes[name] = digest(raw)
            if name.endswith('.json') or name == 'license.txt':
                txt.writestr(name,raw)
                texts[name] = digest(raw)
        txt.writestr('TRANSLATIONS-MANIFEST.json',dump({'revision':rev,'repository':'gs-applabs/Pagkosmia-Logotechnia','files':texts}))
        txt.writestr('README.md',f'# {rev} translations only\nOriginals, Greek drafts, catalogues and metadata. No application code or artwork files.\n')
    for path, expected in [(data,hashes),(text,texts)]:
        with zipfile.ZipFile(path) as z:
            require(z.testzip() is None and all(digest(z.read(k))==v for k,v in expected.items()), f'Archive verification failed: {path}')
    with data.open('rb') as f:
        sha=hashlib.file_digest(f,'sha256').hexdigest()
    manifest={'corpus':rev,'release':f'data-{rev.lower()}','asset':data.name,'sha256':sha,'bytes':data.stat().st_size,'files':hashes}
    (out / f'consolidated-manifest-{rev.lower()}.json').write_bytes(dump(manifest))
    print('PASS full publication:', rev, len(hashes), 'files')


def main():
    ap=argparse.ArgumentParser(description=__doc__)
    ap.add_argument('--base', required=True,type=Path)
    ap.add_argument('--manifest',type=Path,default=Path('data/consolidated-manifest.json'))
    ap.add_argument('--queue',type=Path,default=Path('data/translation-queue.json'))
    ap.add_argument('--output',type=Path,default=Path('translation-output'))
    ap.add_argument('--publish',action='store_true')
    args=ap.parse_args()
    pinned=json.loads(args.manifest.read_text(encoding='utf-8'))
    q=json.loads(args.queue.read_text(encoding='utf-8'))
    require(q['baseRevision']==pinned['corpus'],'Queue/pinned revision mismatch')
    ps=[json.loads(Path(safe_name(p)).read_text(encoding='utf-8')) for p in q['patches']]
    with zipfile.ZipFile(args.base) as z:
        changed,rev,n=apply(z,pinned,ps)
        require(rev==q['workingRevision'],'Queue revision mismatch')
        if changed:
            i=json.loads(changed['wpf-inventory.json'])['Counts']
        else:
            raw=z.read('wpf-inventory.json');require(digest(raw)==pinned['files']['wpf-inventory.json'],'Base inventory mismatch')
            i=json.loads(raw)['Counts']
        require(i['alignedGreekBlocks']==q['alignedGreekBlocks'] and i['originalBlocks']==q['originalBlocks'],'Queue count mismatch')
    args.output.mkdir(parents=True,exist_ok=True)
    for name,raw in changed.items():
        p=args.output/'changed'/name;p.parent.mkdir(parents=True,exist_ok=True);p.write_bytes(raw)
    (args.output/'report.json').write_bytes(dump({'revision':rev,'base':q['baseRevision'],'newBlocks':n,'counts':i,'changedFiles':{k:digest(v) for k,v in changed.items()}}))
    print(f'PASS queue {rev}: {n} additions, {len(changed)} changed files')
    if args.publish:
        require(bool(changed),'No new translations to publish')
        publish(args.base,pinned,changed,rev,args.output)

if __name__=='__main__':
    main()