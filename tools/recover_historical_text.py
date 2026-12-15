"""Reassemble already-public historical packets into offline review workbooks.

This is NOT R260 canonical recovery. Missing source stays missing, no new
translations, no editorial credit, no release publication.
"""
import argparse
import hashlib
import json
from pathlib import Path, PurePosixPath

def digest(raw):
    return hashlib.sha256(raw).hexdigest()

def git_blob(raw):
    return hashlib.sha1(b'blob '+str(len(raw)).encode('ascii')+b'\0'+raw).hexdigest()

def require(ok, message):
    if not ok:
        raise ValueError(message)

def read_json(path):
    return json.loads(path.read_bytes())

def safe(root, name):
    rel=PurePosixPath(name)
    require(not rel.is_absolute() and rel.parts and '..' not in rel.parts and '\\' not in name and ':' not in name, 'Unsafe path')
    path=root.joinpath(*rel.parts)
    require(path.resolve().is_relative_to(root.resolve()), 'Path escapes root')
    return path

def assemble(root):
    root=root.resolve()
    index=read_json(root/'data/recovered-history/index.json')
    require(not index['canonicalAlignmentVerified'] and not index['editorialCertification'], 'Unexpected historical status')
    outputs={}
    packets=set()
    counts={'rows':0,'paired':0,'greekOnly':0}
    report=[]
    for work in index['works']:
        name=work['work']
        require(name not in outputs, 'Duplicate work')
        safe(root,name)
        rows=[]
        ids=set()
        for pin in work['packets']:
            p=pin['path']
            require(p.startswith('data/recovered-history/') and p not in packets, 'Duplicate or nonhistorical packet')
            packets.add(p)
            raw=safe(root,p).read_bytes()
            require(git_blob(raw)==pin['blob'], 'Packet blob mismatch: '+p)
            packet=json.loads(raw)
            require(packet['work']==name and len(packet['rows'])==pin['rows'], 'Packet scope mismatch')
            require(packet['rows'][0]['blockId']==pin['first'] and packet['rows'][-1]['blockId']==pin['last'], 'Packet boundary mismatch')
            paired=0
            for row in packet['rows']:
                ident=row['blockId']
                require(row['work']==name and ident not in ids, 'Duplicate or foreign block')
                ids.add(ident)
                fr=row.get('originalText')
                el=row['after']
                require(isinstance(el,str) and bool(el.strip()), 'Empty Greek')
                source_hash=row.get('originalTextSha256')
                if fr is not None:
                    require(isinstance(fr,str) and bool(fr.strip()) and digest(fr.encode('utf-8'))==source_hash, 'Source SHA256 mismatch: '+ident)
                    paired+=1
                rows.append({'id':ident,'fr':fr,'el':el,'sourceSha256':source_hash,
                             'greekSha256':digest(el.encode('utf-8')),
                             'packet':p,'round':row.get('round'),'sourceAvailable':fr is not None})
            require(paired==pin['paired'], 'Packet pairing mismatch')
        paired=sum(r['sourceAvailable'] for r in rows)
        require(len(rows)==work['rows']==work['uniqueIds'] and paired==work['paired'] and len(rows)-paired==work['missingOriginal'], 'Work count mismatch')
        scope=work['historicalScope']
        report.append({'work':name,'rows':len(rows),'paired':paired,'greekOnly':len(rows)-paired,
                       'historicalScope':scope,'canonicalAlignmentVerified':False})
        outputs[name]={'work':name,'status':'historical-review-only','historicalScope':scope,
                       'canonicalAlignmentVerified':False,'editorialCertification':False,'rows':rows}
        counts['rows']+=len(rows)
        counts['paired']+=paired
        counts['greekOnly']+=len(rows)-paired
    require(len(packets)==index['packetFiles'] and counts=={'rows':index['totalRows'],'paired':index['pairedRows'],'greekOnly':index['greekOnlyRows']}, 'Historical aggregate mismatch')
    return outputs,{'status':'verified-historical-workbooks-not-R260','packets':len(packets),'counts':counts,
                    'works':report,'canonicalAlignmentVerified':False,'editorialCertification':False}

def apply_verified_overlay(root,outputs,report):
    """Attach the durable public-source recovery without changing Greek or base evidence."""
    overlay_path=root/'data/recovered-history/source-overlays/public-originals-R376.json'
    proof=read_json(root/'data/recovered-history/source-overlays/public-originals-R376-report.json')
    raw=overlay_path.read_bytes()
    require(digest(raw)==proof['overlaySha256'],'Persisted overlay SHA256 mismatch')
    overlay=json.loads(raw)
    require(not overlay['canonicalAlignmentVerified'] and not overlay['editorialCertification'], 'Unexpected recovered-source status')
    missing={(name,row['id']):row for name,work in outputs.items() for row in work['rows'] if not row['sourceAvailable']}
    recovered=set()
    for entry in overlay['rows']:
        key=(entry['work'],entry['id'])
        require(key in missing and key not in recovered,'Unexpected or duplicate recovered original')
        row=missing[key]
        require(digest(entry['originalText'].encode('utf-8'))==entry['sourceSha256']==row['sourceSha256'],'Recovered original hash mismatch')
        require(entry['sourceUrl'].startswith('https://fr.wikisource.org/') and entry['sourceRevision'] and entry['attribution'] and entry['license'],'Missing source attribution')
        row['fr']=entry['originalText']
        row['sourceAvailable']=True
        row['sourceRecovery']={k:entry[k] for k in ('sourceUrl','sourceRevision','attribution','license')}
        recovered.add(key)
    require(len(recovered)==proof['exactRecovered']==1105 and recovered==set(missing),'Incomplete recovered source set')
    report['baseCounts']=report['counts'].copy()
    report['counts']['paired']+=len(recovered)
    report['counts']['greekOnly']-=len(recovered)
    report['sourceOverlaySha256']=proof['overlaySha256']
    report['exactRecovered']=len(recovered)
    for work in report['works']:
        n=sum(key[0]==work['work'] for key in recovered)
        work['paired']+=n
        work['greekOnly']-=n
    require(report['counts']=={'rows':5256,'paired':5256,'greekOnly':0},'Recovered workbooks count mismatch')
    return outputs,report

def run(root,output,include_recovered=False):
    root,output=root.resolve(),output.resolve()
    require(not output.exists() and not output.is_relative_to(root), 'Use a new output directory outside checkout')
    outputs,report=assemble(root)
    if include_recovered:
        outputs,report=apply_verified_overlay(root,outputs,report)
    output.mkdir(parents=True,exist_ok=False)
    hashes={}
    for name,obj in outputs.items():
        dest=safe(output,name)
        dest.parent.mkdir(parents=True,exist_ok=True)
        raw=(json.dumps(obj,ensure_ascii=False,indent=2)+'\n').encode('utf-8')
        dest.write_bytes(raw)
        require(dest.read_bytes()==raw,'Readback mismatch')
        hashes[name]=digest(raw)
    report['workbookSha256']=hashes
    (output/'report.json').write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    return report

if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--root',type=Path,default=Path(__file__).resolve().parents[1])
    p.add_argument('--output',type=Path,required=True)
    p.add_argument('--include-recovered',action='store_true',help='Attach every exact public original from the durable overlay')
    a=p.parse_args()
    print(json.dumps(run(a.root,a.output,a.include_recovered),ensure_ascii=False))
