"""Verify the offline library against the pinned manifest before a production build."""
from pathlib import Path
import hashlib, json, sys

root = Path(__file__).resolve().parents[1]
corpus = Path(sys.argv[1]) if len(sys.argv) > 1 else root / 'PGK.Desktop.Wpf' / 'Data' / 'Corpus'
manifest = json.loads((root / 'data/consolidated-manifest.json').read_text(encoding='utf-8'))
# prepare_corpus.py regenerates these two indexes from the pinned books.
derived = {'wpf-index.json', 'wpf-inventory.json'}
if (corpus / 'CI-FIXTURE.txt').exists():
    raise SystemExit('Production build requested on a CI fixture')
for name, expected in manifest['files'].items():
    path = corpus / name
    if not path.is_file():
        raise SystemExit(f'Missing library file: {name}')
    if name in derived:
        continue
    with path.open('rb') as f:
        if hashlib.file_digest(f, 'sha256').hexdigest() != expected:
            raise SystemExit(f'Library hash mismatch: {name}')
print(f'PASS library {manifest["corpus"]}: {len(manifest["files"])} pinned files')
