"""Verify the unified source before building; generated outputs are never inputs."""
import argparse,hashlib,json,pathlib
p=argparse.ArgumentParser();p.add_argument('root',type=pathlib.Path);a=p.parse_args();root=a.root.resolve()
m=json.loads((root/'SOURCE-MANIFEST.json').read_text(encoding='utf-8-sig'))
for name,expected in m['files'].items():
 f=(root/name).resolve()
 if not f.is_relative_to(root) or not f.is_file():raise SystemExit(f'Missing/unsafe source: {name}')
 with f.open('rb') as stream:actual=hashlib.file_digest(stream,'sha256').hexdigest()
 if actual!=expected:raise SystemExit(f'Source hash mismatch: {name}')
print(f"PASS source {m['revision']}: {len(m['files'])} SHA256 entries")
