"""Recover exact pinned corpus members from an installed or extracted PGK payload.

Read-only against the source. Never execute installers, publish, or overwrite
existing output. A matching member is reusable; a mismatching member is not
a current canonical file, even when its literary content looks similar.
"""
import argparse
import hashlib
import json
import shutil
import zipfile
from pathlib import Path, PurePosixPath

ROOT = Path(__file__).resolve().parents[1]

def sha(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()

def safe_member(root, name):
    rel = PurePosixPath(name)
    if rel.is_absolute() or not rel.parts or any(
        p in ('.', '..') or '\\' in p or ':' in p for p in rel.parts
    ):
        raise ValueError('Unsafe member: ' + name)
    p = root.joinpath(*rel.parts)
    if not p.resolve().is_relative_to(root.resolve()):
        raise ValueError('Member escapes root: ' + name)
    return p

def audit(source, manifest, output):
    source, output = source.resolve(strict=True), output.resolve()
    if not source.is_dir() or output.exists() or output.is_relative_to(source):
        raise ValueError('Use an existing corpus and a new output outside it')
    if (source / 'CI-FIXTURE.txt').exists():
        raise ValueError('Synthetic data cannot be recovered as canonical')
    expected = manifest['files']
    text = {n: h for n,h in expected.items() if n.endswith('.json') or n == 'license.txt'}
    rows = []
    output.mkdir(parents=True, exist_ok=False)
    recovered = output / 'exact-members'
    for name, wanted in sorted(expected.items()):
        p = safe_member(source, name)
        row = {'path':name, 'expectedSha256':wanted, 'text':name in text}
        if not p.is_file():
            row['status'] = 'missing'
        else:
            actual = sha(p)
            row['actualSha256'] = actual
            row['status'] = 'exact' if actual == wanted else 'different'
            if actual == wanted:
                dest = safe_member(recovered, name)
                dest.parent.mkdir(parents=True, exist_ok=True)
                shutil.copyfile(p, dest)
                if sha(dest) != wanted:
                    raise ValueError('Copy readback mismatch: ' + name)
        rows.append(row)
    statuses = {k:sum(r['status']==k for r in rows) for k in ('exact','missing','different')}
    exact_text = sum(r['text'] and r['status']=='exact' for r in rows)
    archive = None
    if exact_text == len(text):
        # This is not the original release ZIP. The individual pinned bytes
        # and member set are independently verified, not the original ZIP hash.
        archive = output / f"PGK-{manifest['corpus']}-reconstructed-text.zip"
        with zipfile.ZipFile(archive,'x',zipfile.ZIP_DEFLATED) as z:
            for n in sorted(text):
                z.write(safe_member(recovered,n),n)
            z.writestr('TRANSLATIONS-MANIFEST.json',json.dumps({
                'revision':manifest['corpus'],'files':text},ensure_ascii=False))
            z.writestr('README.md','Reconstructed from exact installed members; original release ZIP identity not asserted.\n')
        with zipfile.ZipFile(archive) as z:
            if z.testzip() is not None or any(hashlib.sha256(z.read(n)).hexdigest()!=h for n,h in text.items()):
                raise ValueError('Reconstructed archive readback mismatch')
    report = {'revision':manifest['corpus'],'source':str(source),'counts':statuses,
              'textExpected':len(text),'textExact':exact_text,
              'memberVerifiedTextArchive':archive.name if archive else None,
              'originalReleaseArchiveVerified':False,'productionPublished':False,
              'editorialCertification':False,'members':rows}
    (output/'installed-corpus-audit.json').write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    return report

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--corpus',required=True,type=Path,help='Installed or extracted Corpus directory')
    parser.add_argument('--manifest',type=Path,default=ROOT/'data/consolidated-manifest.json')
    parser.add_argument('--output',required=True,type=Path)
    args = parser.parse_args()
    report = audit(args.corpus,json.loads(args.manifest.read_text(encoding='utf-8-sig')),args.output)
    print(json.dumps({k:v for k,v in report.items() if k!='members'},ensure_ascii=False))

if __name__ == '__main__':
    main()
