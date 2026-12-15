"""Pack the offline reader and its editions for inclusion in the executable."""

from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile

app = Path(__file__).resolve().parent
site = app / 'site'
target = app / 'content.zip'
staged = target.with_suffix('.part')
files = {
    path.relative_to(site).as_posix(): path
    for path in sorted(site.rglob('*'))
    if path.is_file() and not any(part.startswith('.') for part in path.relative_to(site).parts)
    and path.suffix not in {'.tmp','.part'}
}
if not {'index.html','catalog.json','hugo/catalogue.json','verne/catalogue.json','lupin/catalogue.json'} <= files.keys():
    raise ValueError('The published library is incomplete')

try:
    with ZipFile(staged,'w',compression=ZIP_DEFLATED,compresslevel=6) as archive:
        for name, path in files.items():
            archive.write(path,name)
    with ZipFile(staged) as archive:
        if set(archive.namelist()) != files.keys() or archive.testzip() is not None:
            raise ValueError('The embedded collection failed its integrity check')
    staged.replace(target)
finally:
    staged.unlink(missing_ok=True)
print(f'Embedded {len(files)} files in {target.stat().st_size:,} bytes.')
