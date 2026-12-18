"""Read-only integrity triage of repository JSON and optional real corpus.

No network, no automatic repairs, no certification. Reports contain IDs and
hashes, not literary extracts, to avoid redistributing protected text.
"""
import argparse
import collections
import hashlib
import json
import re
import unicodedata
import zipfile
from pathlib import Path

LANG = {"el","gr","fr","en","de","it","es","ru","pt","la","grc","nl","sv","pl","cs","da","no","fi","hu","ro","tr","uk","ar","he","zh","ja"}
FIELDS = LANG | {"original","originalText","sourceText","source","text","translation","translatedText","after","before","correctedText"}
ID_KEYS = ("witnessId","canonicalId","blockId","id","sourceLine")
GAP = re.compile(r"\[(?:illegible|unreadable|lacuna|missing text|illisible|texte manquant|δυσανάγνωστ[οη]|λείπει κείμενο)[^\]]*\]|<gap(?:\s[^>]*)?/?>", re.I)
MOJI = re.compile(r"(?:Ã[\u0080-\u00bf]|Â[\u0080-\u00bf]|â€|Î[\u0080-\u00bf]|Ï[\u0080-\u00bf])")
CONTROL = re.compile(r"[\ufffd\u0000-\u0008\u000b\u000c\u000e-\u001f]")
URL = re.compile(r"^\s*(?:https?://|file:|data:)", re.I)

def digest(raw):
    return hashlib.sha256(raw).hexdigest()

def norm(s):
    return " ".join(unicodedata.normalize("NFC",s).split())

def identifier(row):
    return next((str(row[k]) for k in ID_KEYS if row.get(k) is not None), None)

def analyze(raw, name, scope):
    result = {"path":name,"scope":scope,"sha256":digest(raw),"fields":0,"rowObjects":0,"flags":[],"classifiedRepeated":{}}
    def flag(pointer, row, field, kind, value=None, severity="review"):
        r = {"pointer":pointer,"id":identifier(row),"field":field,"kind":kind,"severity":severity}
        if isinstance(value,str):
            r["textSha256"]=digest(value.encode("utf-8",errors="surrogatepass"))
        result["flags"].append(r)
    try:
        root=json.loads(raw.decode("utf-8-sig"))
    except (UnicodeError, ValueError, RecursionError):
        flag("",{},None,"invalid-json-or-encoding",severity="error")
        return result

    def walk(obj, pointer="", row_context=False):
        if isinstance(obj,list):
            seen={}
            previous={}
            for i,item in enumerate(obj):
                p=f"{pointer}/{i}"
                if isinstance(item,dict):
                    ident=identifier(item)
                    if ident is not None:
                        peers=seen.setdefault(ident,[])
                        if peers:
                            work=item.get("work") or item.get("workPath")
                            same=[q for q in peers if not work or not (q.get("work") or q.get("workPath")) or (q.get("work") or q.get("workPath"))==work]
                            classification=None
                            if not same:
                                classification="different-work-same-local-id"
                            elif pointer.endswith("/edits") and all(isinstance(q.get("before"),str) and q["before"] and isinstance(item.get("before"),str) and item["before"] and isinstance(q.get("after"),str) and isinstance(item.get("after"),str) and q["before"] not in item["before"] and item["before"] not in q["before"] for q in same):
                                classification="distinct-edit-anchors-same-block"
                            elif isinstance(item.get("before"),str) and item["before"] and any(q.get("after")==item["before"] for q in same):
                                classification="chained-editorial-revision"
                            if classification:
                                counts=result["classifiedRepeated"]
                                counts[classification]=counts.get(classification,0)+1
                            else:
                                flag(p,item,None,"repeated-id-in-array",severity="review")
                        peers.append(item)
                    for key in LANG | {"source","original","sourceText","originalText"}:
                        value=item.get(key)
                        if isinstance(value,str) and not URL.match(value):
                            v=norm(value)
                            if len(v)>=60 and previous.get(key)==v:
                                flag(p,item,key,"adjacent-identical-text",value)
                            previous[key]=v
                        else:
                            previous.pop(key,None)
                else:
                    previous.clear()
                walk(item,p,row_context)
            return
        if not isinstance(obj,dict):
            return
        row=identifier(obj) is not None or row_context
        if row and any(k in obj for k in FIELDS):
            result["rowObjects"]+=1
        for key,value in obj.items():
            p=f"{pointer}/{key.replace('~','~0').replace('/','~1')}"
            if isinstance(value,str) and key in FIELDS and row and not URL.match(value):
                result["fields"]+=1
                if CONTROL.search(value) or any(0xd800<=ord(c)<=0xdfff for c in value):
                    flag(p,obj,key,"invalid-character",value,"error")
                if MOJI.search(value):
                    flag(p,obj,key,"possible-mojibake",value)
                if GAP.search(value):
                    flag(p,obj,key,"explicit-gap-marker",value)
                if re.search(r"\w[-\u00ad]\s*\n\s*\w",value):
                    flag(p,obj,key,"possible-line-wrap-hyphen",value)
                if key=="el" and obj.get("witnessId") and not value.strip():
                    flag(p,obj,key,"empty-translation-candidate",value,"error")
                if key in {"source","original","sourceText","originalText"} and not value.strip() and obj.get("kind") not in {"image","illustration","ornament"}:
                    flag(p,obj,key,"empty-source-field",value)
            elif isinstance(value,(list,dict)):
                walk(value,p,key in {"rows","blocks","changes","sections","edits","corrections","entries","paragraphs"})
        if obj.get("witnessId") and obj.get("sourceLine") is not None and not isinstance(obj.get("el"),str):
            flag(pointer,obj,"el","missing-translation-candidate",severity="error")
    walk(root)
    return result

def scan(repo, corpus=None):
    results=[]
    for folder in ("data","history"):
        for path in sorted((repo/folder).rglob("*.json")):
            if path.is_file() and not path.is_symlink():
                scope="repository-current" if folder=="data" else "repository-history"
                try:
                    results.append(analyze(path.read_bytes(),path.relative_to(repo).as_posix(),scope))
                except OSError:
                    results.append({"path":str(path.relative_to(repo)),"scope":scope,"fields":0,"rowObjects":0,"flags":[{"kind":"read-error","severity":"error"}]})
    if corpus is not None:
        if corpus.is_dir():
            if (corpus/"CI-FIXTURE.txt").exists():
                raise ValueError("Synthetic corpus cannot represent real literary data")
            for path in sorted(corpus.rglob("*.json")):
                if path.is_file() and not path.is_symlink():
                    results.append(analyze(path.read_bytes(),path.relative_to(corpus).as_posix(),"supplied-corpus"))
        else:
            with zipfile.ZipFile(corpus) as z:
                if any(Path(n).name=="CI-FIXTURE.txt" for n in z.namelist()):
                    raise ValueError("Synthetic corpus cannot represent real literary data")
                for member in sorted(z.infolist(),key=lambda x:x.filename):
                    if not member.is_dir() and member.filename.endswith(".json"):
                        results.append(analyze(z.read(member),member.filename,"supplied-corpus"))
    counts={}
    for scope in ("repository-current","repository-history","supplied-corpus"):
        rr=[r for r in results if r["scope"]==scope]
        kinds=collections.Counter(f["kind"] for r in rr for f in r["flags"])
        classified=collections.Counter()
        for item in rr:
            classified.update(item.get("classifiedRepeated",{}))
        counts[scope]={"files":len(rr),"filesWithText":sum(r["fields"]>0 for r in rr),"fields":sum(r["fields"] for r in rr),"rowObjects":sum(r["rowObjects"] for r in rr),"flaggedFiles":sum(bool(r["flags"]) for r in rr),"flags":sum(kinds.values()),"byKind":dict(sorted(kinds.items())),"classifiedRepeated":dict(sorted(classified.items()))}
    return {"schemaVersion":1,"scope":"mechanical-triage-only","counts":counts,"corpusSupplied":corpus is not None,"canonicalCoverageVerified":False,"sourceCollationComplete":False,"editorialCertification":False,"productionIntegrated":False,"files":results}

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo",type=Path,default=Path(__file__).resolve().parents[1])
    parser.add_argument("--corpus",type=Path)
    parser.add_argument("--output",type=Path,required=True)
    args=parser.parse_args()
    report=scan(args.repo.resolve(),args.corpus)
    args.output.parent.mkdir(parents=True,exist_ok=True)
    args.output.write_text(json.dumps(report,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
    print(json.dumps({k:v for k,v in report.items() if k!="files"},ensure_ascii=False,indent=2))
    for item in report["files"]:
        if item["flags"]:
            kinds=collections.Counter(x["kind"] for x in item["flags"])
            # Current review gets all identifiers; large historical repetitions are summarized.
            limit=100 if item["scope"]=="repository-current" else 5
            print("REVIEW " + json.dumps({"path":item["path"],"scope":item["scope"],"kinds":dict(kinds),"examples":item["flags"][:limit]},ensure_ascii=False))

if __name__=="__main__":
    main()
