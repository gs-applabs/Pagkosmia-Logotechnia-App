"""Create cumulative offline update, retaining verified prior corpus hashes."""
import argparse,hashlib,json,pathlib,zipfile
p=argparse.ArgumentParser();p.add_argument('previous_update',type=pathlib.Path);p.add_argument('output',type=pathlib.Path);args=p.parse_args()
root=pathlib.Path(__file__).resolve().parents[2];site=root/'Source/site';sha=lambda b:hashlib.sha256(b).hexdigest()
with zipfile.ZipFile(args.previous_update) as prev,zipfile.ZipFile(args.output,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
 old=json.loads(prev.read('manifest.json'));manifest={'schema':'pgk-corpus-update-v2','from':list(dict.fromkeys(old['from']+[old['to']])),'to':'R74','files':[]}
 for e in old['files']:
  n=e['path'];before=prev.read('payload/'+n);assert sha(before)==e['newSha256'];new=(site/n).read_bytes();manifest['files'].append(dict(path=n,acceptedOldSha256=list(dict.fromkeys(e['acceptedOldSha256']+[sha(before)])),newSha256=sha(new)));z.writestr('payload/'+n,new)
 z.writestr('manifest.json',json.dumps(manifest,indent=2));z.write(root/'Wpf/tools/update-corpus.ps1','Update-Corpus.ps1');z.write(root/'Wpf/tools/update-corpus.cmd','Update-Corpus.cmd')
 z.writestr('README.txt','Extract all files into a separate folder. Close the app. Run Update-Corpus.cmd. Default installation folder is detected automatically. For portable installation, specify its root when asked. No user settings changed. Old and new SHA256 checked; backup retained. R68 binary unchanged. Supports exact R68/R70/R71/R72/R73 corpora.\n')
with zipfile.ZipFile(args.output) as z:assert z.testzip() is None
