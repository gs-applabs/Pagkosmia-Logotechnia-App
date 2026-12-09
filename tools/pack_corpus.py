"""Pack Data/Corpus into the release data asset and pin it in data/consolidated-manifest.json."""
from pathlib import Path
import hashlib, json, zipfile

root = Path(__file__).resolve().parents[1]
corpus = root / 'PGK.Desktop.Wpf' / 'Data' / 'Corpus'
if (corpus / 'CI-FIXTURE.txt').exists():
    raise SystemExit('Refusing to pack a CI fixture.')


def sha(path):
    with path.open('rb') as f:
        return hashlib.file_digest(f, 'sha256').hexdigest()


# wpf-art holds derived PNGs, rebuilt by prepare_corpus.py; they are never pinned.
files = {}
for path in sorted(corpus.rglob('*')):
    parts = path.relative_to(corpus).parts
    if path.is_file() and parts[0] != 'wpf-art' and not any(v.startswith('.') for v in parts):
        files['/'.join(parts)] = path
asset = root / 'PGK-R74-data.zip'
with zipfile.ZipFile(asset, 'w', zipfile.ZIP_DEFLATED, compresslevel=6) as out:
    for name, path in files.items():
        out.write(path, name)
manifest = {'corpus': 'R74', 'release': 'data-r74', 'asset': asset.name, 'sha256': sha(asset), 'bytes': asset.stat().st_size,
            'files': {name: sha(path) for name, path in files.items()}}
(root / 'data').mkdir(exist_ok=True)
(root / 'data' / 'consolidated-manifest.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
print(f'PASS: {len(files)} files, {asset.stat().st_size:,} bytes, sha256 {manifest["sha256"]}')
