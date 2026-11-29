"""Import the pinned offline library asset into Data/Corpus. Never overwrites an existing real library."""
from pathlib import Path
import hashlib, json, shutil, sys, zipfile

root = Path(__file__).resolve().parents[1]
manifest = json.loads((root / 'data/consolidated-manifest.json').read_text(encoding='utf-8'))
asset = Path(sys.argv[1])
with asset.open('rb') as f:
    if hashlib.file_digest(f, 'sha256').hexdigest() != manifest['sha256']:
        raise SystemExit('Data asset SHA-256 mismatch')
target = root / 'PGK.Desktop.Wpf' / 'Data' / 'Corpus'
if target.exists() and not (target / 'CI-FIXTURE.txt').exists():
    raise SystemExit(f'{target} already holds a library; move it away first.')
with zipfile.ZipFile(asset) as z:
    if set(z.namelist()) != set(manifest['files']):
        raise SystemExit('Data asset file list differs from the manifest')
    if target.exists():
        shutil.rmtree(target)  # only ever a CI fixture, checked above
    # extractall() strips drive letters and parent references from member names.
    z.extractall(target)
print(f'PASS: imported {len(manifest["files"])} files into {target}')
