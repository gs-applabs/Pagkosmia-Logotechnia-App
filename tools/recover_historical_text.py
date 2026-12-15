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

def run(root,output):
    root,output=root.resolve(),output.resolve()
    require(not output.exists() and not output.is_relative_to(root), 'Use a new output directory outside checkout')
    outputs,report=assemble(root)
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
    a=p.parse_args()
    print(json.dumps(run(a.root,a.output),ensure_ascii=False))
