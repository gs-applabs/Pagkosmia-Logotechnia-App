"""Package the complete existing tested Windows runtime with the active corpus.
Does not compile code; refuses incompatible or unverified runtime/corpus inputs.
"""
import argparse, hashlib, json, pathlib, zipfile, shutil, struct

def digest(p):
 with p.open('rb') as f: return hashlib.file_digest(f,'sha256').hexdigest()
def main():
 p=argparse.ArgumentParser();p.add_argument('runtime',type=pathlib.Path);p.add_argument('prior_portable',type=pathlib.Path);p.add_argument('site',type=pathlib.Path);p.add_argument('out',type=pathlib.Path);a=p.parse_args()
 a.out.parent.mkdir(parents=True,exist_ok=True)
 with zipfile.ZipFile(a.runtime) as runtime,zipfile.ZipFile(a.prior_portable) as old:
  assert runtime.testzip() is None
  names={n for n in runtime.namelist() if not n.endswith('/')}; assert 'PGK.Desktop.Wpf.exe' in names and not any(n.startswith('Corpus/') for n in names)
  for n in names: assert hashlib.sha256(runtime.read(n)).digest()==hashlib.sha256(old.read(n)).digest(),n
  corpus={x.filename[7:] for x in old.infolist() if x.filename.startswith('Corpus/') and not x.is_dir()}
  local={x.relative_to(a.site).as_posix() for x in a.site.rglob('*') if x.is_file()}
  assert corpus==local,(sorted(corpus-local),sorted(local-corpus))
  changed=[]
  with zipfile.ZipFile(a.out,'w',zipfile.ZIP_DEFLATED,compresslevel=5) as z:
   for n in sorted(names): z.writestr(n,runtime.read(n))
   for n in sorted(local):
    data=(a.site/n).read_bytes(); before=old.read('Corpus/'+n)
    if data!=before: changed.append(n)
    z.writestr('Corpus/'+n,data)
  with zipfile.ZipFile(a.out) as z:
   assert z.testzip() is None
   assert set(z.namelist())==names|{'Corpus/'+n for n in local}
   for n in names:assert hashlib.sha256(z.read(n)).digest()==hashlib.sha256(runtime.read(n)).digest()
   for n in local:assert hashlib.sha256(z.read('Corpus/'+n)).digest()==hashlib.sha256((a.site/n).read_bytes()).digest()
   size=sum(i.file_size for i in z.infolist())
  report={'binaryBase':'R68 Windows x64 CI artifact','corpusRevision':'R74','runtimeFiles':len(names),'corpusFiles':len(local),'changedCorpusFiles':changed,'sha256':digest(a.out),'zipBytes':a.out.stat().st_size,'uncompressedBytes':size,'scope':'byte verification only; complete corpus runtime QA not executed by this script'}
  a.out.with_suffix('.json').write_text(json.dumps(report,indent=2)+'\n');print(json.dumps(report,indent=2))
if __name__=='__main__':main()
