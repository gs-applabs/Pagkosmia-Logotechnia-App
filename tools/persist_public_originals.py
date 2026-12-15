"""Persist the public source overlay only from the pinned successful recovery artifact.

Checks all 1105 historical missing-source IDs and SHA-256, with no private
archive access, no changes to Greek translations, no canonical credit.
"""
import argparse
import hashlib
import json
from pathlib import Path
from tools.recover_public_originals import pinned_missing, sha
from tools.recover_historical_text import require

ROOT=Path(__file__).resolve().parents[1]
PIN='ee5597f60bd39347e7aa607ae93b7813ba545c7c8738f4555c796477e47032c5'
ARTIFACT=16840797347
RUN=49458168480
SEED='data/recovered-history/source-overlays/residual-29-exact.json'
OUT='data/recovered-history/source-overlays/public-originals-R376.json'
REPORT='data/recovered-history/source-overlays/public-originals-R376-report.json'

def verify(root, artifact):
    missing=pinned_missing(root)
    raw=(artifact/'source-overlay.json').read_bytes()
    require(hashlib.sha256(raw).hexdigest()==PIN,'Pinned artifact overlay digest mismatch')
    original=json.loads(raw)
    report=json.loads((artifact/'report.json').read_bytes())
    require(report['exactRecovered']==1076 and report['unmatched']==29 and report['overlaySha256']==PIN,'Artifact report mismatch')
    residual=json.loads((root/SEED).read_bytes())
    require(len(original['rows'])==1076 and len(residual['rows'])==29,'Unexpected overlay row count')
    recovered={}
    for row in original['rows']+residual['rows']:
        key=(row['work'],row['id'])
        require(key in missing and key not in recovered,'Duplicate or unexpected historical source: '+str(key))
        require(sha(row['originalText'])==row['sourceSha256']==missing[key]['sourceSha256'],'Historic source hash mismatch: '+str(key))
        require(row['sourceUrl'].startswith('https://fr.wikisource.org/') and row['sourceRevision'] and row['attribution'] and row['license'],'Missing public source provenance')
        recovered[key]=row
    require(len(missing)==1105 and set(recovered)==set(missing),'Incomplete recovered source set')
    overlay={'status':'exact-historical-source-overlay','canonicalAlignmentVerified':False,
             'editorialCertification':False,'rows':[recovered[key] for key in sorted(recovered)]}
    encoded=(json.dumps(overlay,ensure_ascii=False,indent=2)+'\n').encode('utf-8')
    proof={'sourceRun':RUN,'sourceArtifact':ARTIFACT,'sourceArtifactOverlaySha256':PIN,
           'exactRecovered':len(recovered),'unmatched':0,'historicalPackets':72,
           'historicalPairedBefore':4151,'historicalPairedAfter':5256,
           'byWork':{w:sum(k[0]==w for k in recovered) for w in sorted({k[0] for k in recovered})},
           'overlaySha256':hashlib.sha256(encoded).hexdigest(),
           'canonicalAlignmentVerified':False,'editorialCertification':False,
           'fullR260Recovered':False}
    return encoded,proof

def run(root,artifact):
    root,artifact=root.resolve(),artifact.resolve()
    encoded,proof=verify(root,artifact)
    for name,raw in ((OUT,encoded),(REPORT,(json.dumps(proof,indent=2)+'\n').encode('utf-8'))):
        path=root/name
        if path.exists():
            require(path.read_bytes()==raw,'Refusing to overwrite different evidence')
        else:
            path.write_bytes(raw)
        require(path.read_bytes()==raw,'Readback mismatch')
    return proof

if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--root',type=Path,default=ROOT)
    p.add_argument('--artifact',type=Path,required=True)
    a=p.parse_args()
    print(json.dumps(run(a.root,a.artifact)))
