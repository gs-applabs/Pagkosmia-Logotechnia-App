"""Integrate already staged interior art into the verified translation build.
Never use on an installed library or on the pinned base. Held images stay held.
"""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path, PurePosixPath

ROOT = Path(__file__).resolve().parents[1]
BUNDLE = ROOT / 'data/visual-staging/interior-pass31'

def read(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))

def sha(raw):
    return hashlib.sha256(raw).hexdigest()

def require(ok, message):
    if not ok:
        raise ValueError(message)

def safe(root, name):
    rel = PurePosixPath(name)
    require(not rel.is_absolute() and rel.parts and '..' not in rel.parts and '\\' not in name and ':' not in name, 'Unsafe path: ' + name)
    path = root.joinpath(*rel.parts)
    require(path.resolve().is_relative_to(root.resolve()), 'Path outside stage')
    return path

def verify_transfer(bundle):
    transfer = read(bundle / 'transfer-verified.json')
    assets = transfer['assets']
    jobs = read(bundle / 'manifest.json')['jobs']
    require(len(assets) == len(jobs) == 25, 'Unexpected transfer count')
    indexed = {a['name']: a for a in assets}
    require(len(indexed) == 25 and len({a['sha256'] for a in assets}) == 25, 'Duplicate transfer')
    require(len({j['source_png'] for j in jobs}) == 25 and {j['source_png'] for j in jobs} == set(indexed), 'Transfer/job mismatch')
    for j in jobs:
        a = indexed[j['source_png']]
        raw = safe(bundle, a['name']).read_bytes()
        require(a['work'] == j['work'] and a['sha256'] == j['sha256'] == sha(raw) and a['bytes'] == len(raw), 'Transferred art mismatch: ' + a['name'])
        require(bool(a['eligible']) == bool(j.get('integration_eligible_provisional')), 'Eligibility mismatch')
    return jobs

def verify_inserted(corpus, report, bundle=BUNDLE):
    index = read(corpus / 'wpf-index.json')
    jobs = read(bundle / 'manifest.json')['jobs']
    expected = {(j['work'], j['block_id']): j for j in jobs}
    require(len(expected) == len(jobs), 'Duplicate scene keys')
    require({(a['work'], a['id']) for a in report['images']} == set(expected) and len(report['images']) == len(expected), 'Missing or duplicate scene results')
    seen = set()
    added = [a for a in report['images'] if a['status'] == 'INSERTED_IN_STAGING']
    require(len(added) == report['insertedInStaging'], 'Inserted count mismatch')
    for a in added:
        key = (a['work'], a['id'])
        require(key not in seen, 'Duplicate inserted block')
        seen.add(key)
        job = expected[key]
        require(job.get('integration_eligible_provisional') is True and job['anchor'] == a['anchor'], 'Unexpected inserted scene')
        rows = read(safe(corpus, a['work']))['blocks']
        found = [i for i,b in enumerate(rows) if b['id'] == a['id']]
        require(len(found) == 1 and found[0] > 0, 'Inserted block missing or duplicate')
        at = found[0]
        block, anchor = rows[at], rows[at-1]
        require(block['kind'] == 'art' and block['illustrationStatus'] == 'provisional-editorial-review', 'Art status mismatch')
        require(anchor['id'] == a['anchor'] and sha(anchor['el'].encode('utf-8')) == a['anchorGreekSha256'], 'Anchor mismatch')
        require(block['sceneEvidence']['anchorBlockIds'] == [a['anchor']] and block['sceneEvidence']['anchorGreekSha256'] == a['anchorGreekSha256'], 'Scene evidence mismatch')
        require('figures/' + block['asset'] == a['asset'] and sha(safe(corpus, a['asset']).read_bytes()) == block['assetSha256'] == job['sha256'], 'Art hash mismatch')
        require(a['asset'] in index['Artwork'] and safe(corpus,index['Artwork'][a['asset']]).is_file(), 'Art fallback missing')
    return len(added)

def integrate(corpus, bundle, report_path):
    require(not (corpus / 'CI-FIXTURE.txt').exists(), 'Fixture forbidden')
    jobs = verify_transfer(bundle)
    ledger = read(bundle / 'PGK-pass30-book-inventory.json')
    require(len(ledger['works']) == 117 and len({w['work'] for w in ledger['works']}) == 117, 'Invalid work inventory')
    spec = importlib.util.spec_from_file_location('pgk_interior_import', bundle / 'pgk_import_pass30.py')
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    before, after, results = module.apply_to_stage(corpus,bundle,ledger,jobs)
    report = {'status':'PROVISIONAL_ART_IN_BUILD_STAGE','images':results,
              'insertedInStaging':sum(a['status']=='INSERTED_IN_STAGING' for a in results),
              'before':before,'after':after,'finalEditorialCertification':False}
    require(report['insertedInStaging'] <= sum(bool(j.get('integration_eligible_provisional')) for j in jobs), 'Unexpected import')
    report_path.parent.mkdir(parents=True,exist_ok=True)
    report_path.write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    return report

if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('corpus', type=Path)
    p.add_argument('--report', required=True, type=Path)
    p.add_argument('--verify-only', action='store_true')
    a = p.parse_args()
    if a.verify_only:
        print(json.dumps({'verifiedInsertedArt':verify_inserted(a.corpus,read(a.report)),'editorialCertification':False}))
    else:
        report = integrate(a.corpus,BUNDLE,a.report)
        print(json.dumps({'insertedInStaging':report['insertedInStaging'],'editorialCertification':False}))
