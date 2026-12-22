"""PGK review candidate synchronization; downloads data only, never executable code."""
import argparse
import os
from contextlib import contextmanager
import base64
import hashlib
import json
from pathlib import Path, PurePosixPath
import re
import subprocess
import stat
import sys
import tempfile
import zipfile
from datetime import datetime, timezone

REPO = 'gs-applabs/Pagkosmia-Logotechnia-App'
REGISTRY = 'data/corpus-sync/manifest.json'
BASE_SHA = '1b42541a1cd3c7c24e02df0477bc1ed6b3f3eefb7d2e8f2e2508bb966ed0a6ef'
BASE_NAME = 'PGK-R376-S182B-review-candidate.zip'
ZIP_MANIFEST = 'TRANSLATIONS-MANIFEST.json'
MAX_PATCH_BYTES = 1_000_000
COUNTS = (128919, 128919, 117)
HEX40 = re.compile(r'[0-9a-f]{40}\Z')
HEX64 = re.compile(r'[0-9a-f]{64}\Z')
ID = re.compile(r'[A-Za-z0-9][A-Za-z0-9._-]{0,79}\Z')
PATCH_PATH = re.compile(r'data/corpus-sync/patches/[A-Za-z0-9._-]+\.json\Z')

def check(ok, msg):
    if not ok:
        raise ValueError(msg)

def sha(raw):
    return hashlib.sha256(raw).hexdigest()

def file_sha(path):
    with path.open('rb') as f:
        return hashlib.file_digest(f, 'sha256').hexdigest() if hasattr(hashlib, 'file_digest') else sha(f.read())

def text_sha(value):
    check(isinstance(value, str), 'Expected text')
    return sha(value.encode('utf-8'))

def git_sha(raw):
    return hashlib.sha1(f'blob {len(raw)}\0'.encode('ascii') + raw).hexdigest()

def dump(obj):
    return (json.dumps(obj, ensure_ascii=False, indent=2) + '\n').encode('utf-8')

def load(raw):
    return json.loads(raw)

def atomic_json(path, obj):
    path.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.NamedTemporaryFile(dir=path.parent, delete=False) as t:
        tmp = Path(t.name)
        t.write(dump(obj))
    try:
        tmp.replace(path)
    finally:
        tmp.unlink(missing_ok=True)

def safe_member(name):
    p = PurePosixPath(name)
    check(isinstance(name, str) and name and not p.is_absolute() and '..' not in p.parts and '\\' not in name and ':' not in name and p.as_posix() == name, 'Unsafe member: ' + str(name))

def verify_books(raw):
    index = load(raw['wpf-index.json'])['Works']
    inv = load(raw['wpf-inventory.json'])
    works = {}
    original = aligned = greek = 0
    for w in index:
        path = w.get('Path')
        if not path:
            check(w['OriginalBlocks'] == w['GreekAligned'] == w['GreekBlocks'] == 0, 'Non-text entry has counts')
            continue
        check(path not in works and path in raw, 'Duplicate/missing book: ' + path)
        works[path] = w
        check(sha(raw[path]) == inv['BookHashes'][path], 'Inventory hash mismatch: ' + path)
        blocks = load(raw[path])['blocks']
        check(len({b['id'] for b in blocks}) == len(blocks), 'Duplicate IDs: ' + path)
        lang = w['OriginalLanguage']
        def present(row, field):
            v = row.get(field)
            return isinstance(v, str) and bool(v.strip())
        o = sum(present(b, lang) for b in blocks)
        a = sum(present(b, lang) and present(b, 'el') for b in blocks)
        g = sum(present(b, 'el') for b in blocks)
        check((o,a,g) == (w['OriginalBlocks'],w['GreekAligned'],w['GreekBlocks']), 'Per-book count mismatch: ' + path)
        original += o; aligned += a; greek += g
    check(set(works) == set(inv['BookHashes']), 'Book inventory set mismatch')
    c = inv['Counts']
    check((original, aligned, greek, len(works)) == (c['originalBlocks'],c['alignedGreekBlocks'],c['greekBlocks'],c['textFiles']), 'Aggregate count mismatch')
    check((original, aligned, len(works)) == COUNTS, 'Wrong PGK coverage')
    return works, inv

def read_archive(path, expect_seed=False):
    if expect_seed:
        check(file_sha(path) == BASE_SHA, 'Wrong S182B seed SHA-256; original left intact')
    with zipfile.ZipFile(path) as z:
        names = z.namelist()
        check(len(names) == len(set(names)), 'Duplicate ZIP members')
        for name in names: safe_member(name)
        check(z.testzip() is None, 'ZIP CRC failure')
        m = load(z.read(ZIP_MANIFEST))
        check(m['revision'] == 'R376' and len(m['files']) == 129, 'Wrong text manifest')
        check(set(names) == set(m['files']) | {ZIP_MANIFEST,'README.md'}, 'Unexpected ZIP members')
        raw = {name: z.read(name) for name in m['files']}
        check(all(sha(value) == m['files'][name] for name,value in raw.items()), 'ZIP member SHA-256 mismatch')
        readme = z.read('README.md')
    verify_books(raw)
    return raw,m,readme

def registry_check(reg):
    check(reg['schemaVersion'] == 1 and reg['base']['name'] == BASE_NAME and reg['base']['sha256'] == BASE_SHA, 'Registry base changed or unsupported schema')
    check(reg['channel'] == 'review-candidate', 'Not the review channel')
    entries = reg['packages']
    check(isinstance(entries, list), 'Package list invalid')
    seen_ids, seen_paths = set(),set()
    for e in entries:
        check(ID.fullmatch(e['id']) and PATCH_PATH.fullmatch(e['path']) and HEX40.fullmatch(e['blob']), 'Invalid package reference')
        check(e['id'] not in seen_ids and e['path'] not in seen_paths, 'Duplicate package reference')
        check(type(e['rows']) is int and 0 < e['rows'] <= 10000, 'Invalid package row count')
        seen_ids.add(e['id']); seen_paths.add(e['path'])
    return entries

def apply_packages(raw, entries, fetch):
    works, inv = verify_books(raw)
    books, maps = {},{}
    changed = set()
    changed_rows = 0
    for entry in entries:
        data = fetch(entry['path'])
        check(git_sha(data) == entry['blob'], 'Package Git blob mismatch: ' + entry['id'])
        p = load(data)
        check(p['schemaVersion'] == 1 and p['id'] == entry['id'] and p['baseArchiveSha256'] == BASE_SHA, 'Wrong package identity')
        rows = p['edits']
        check(len(rows) == entry['rows'], 'Package row count mismatch')
        seen = set()
        for e in rows:
            work, bid = e['work'], e['id']
            key = work,bid
            check(key not in seen, 'Duplicate row in package: ' + str(key))
            seen.add(key)
            check(work in works and works[work]['OriginalLanguage'] != 'el', 'Unknown work or Greek original: ' + work)
            if work not in books:
                books[work] = load(raw[work]); maps[work] = {b['id']:b for b in books[work]['blocks']}
            check(bid in maps[work], 'Unknown block: ' + str(key))
            row = maps[work][bid]
            source = row[works[work]['OriginalLanguage']]
            before, after = row.get('el'), e['after']
            check(isinstance(after,str) and after.strip() and isinstance(before,str) and before.strip(), 'Blank Greek: ' + str(key))
            for k in ('sourceSha256','beforeGreekSha256','afterGreekSha256'):
                check(HEX64.fullmatch(e[k]), 'Invalid row hash: ' + str(key))
            check(text_sha(source) == e['sourceSha256'], 'Source conflict: ' + str(key))
            check(text_sha(before) == e['beforeGreekSha256'], 'Greek conflict: ' + str(key))
            check(text_sha(after) == e['afterGreekSha256'], 'Replacement hash mismatch: ' + str(key))
            check(after != before, 'No-op replacement: ' + str(key))
            row['el'] = after
            changed.add(work); changed_rows += 1
    for name in changed:
        raw[name] = dump(books[name]); inv['BookHashes'][name] = sha(raw[name])
    if changed: raw['wpf-inventory.json'] = dump(inv)
    verify_books(raw)
    return changed_rows,len(changed)

def write_snapshot(out, raw, manifest, readme, entries):
    manifest = dict(manifest)
    manifest['files'] = {name:sha(value) for name,value in sorted(raw.items())}
    manifest['reviewSync'] = {'seedSha256':BASE_SHA,'packages':[e['id'] for e in entries], 'editorialCertification':False}
    out.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.NamedTemporaryFile(dir=out.parent, suffix='.zip',delete=False) as f: tmp=Path(f.name)
    try:
        with zipfile.ZipFile(tmp,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=6) as z:
            for name,value in sorted({**raw,ZIP_MANIFEST:dump(manifest),'README.md':readme}.items()):
                info=zipfile.ZipInfo(name,date_time=(2026,1,1,0,0,0)); info.compress_type=zipfile.ZIP_DEFLATED
                z.writestr(info,value,compresslevel=6)
        actual,_,_=read_archive(tmp)
        check(actual == raw, 'Snapshot readback mismatch')
        if out.exists():
            check(file_sha(out) == file_sha(tmp), 'Existing snapshot differs; refusing overwrite')
        else:
            # Same-volume hard link is atomic and never replaces an existing path.
            import os
            os.link(tmp,out)
        return file_sha(out)
    finally: tmp.unlink(missing_ok=True)

class GitHub:
    def __init__(self, gh): self.gh = gh
    def api(self, endpoint):
        # pythonw does not prevent console windows from child console executables.
        # CREATE_NO_WINDOW suppresses the GitHub CLI console for every request.
        flags = subprocess.CREATE_NO_WINDOW if os.name == 'nt' else 0
        p = subprocess.run([self.gh,'api',endpoint], stdin=subprocess.DEVNULL,
                           capture_output=True, timeout=90, check=False,
                           creationflags=flags)
        check(p.returncode == 0,'GitHub CLI request failed: ' + endpoint + '; check network/authentication')
        return load(p.stdout)
    def head(self):
        h = self.api(f'repos/{REPO}/branches/main')['commit']['sha']
        check(HEX40.fullmatch(h), 'Invalid commit SHA'); return h
    def fetch(self,path,commit):
        j = self.api(f'repos/{REPO}/contents/{path}?ref={commit}')
        check(j['type'] == 'file' and j['encoding'] == 'base64', 'Expected text file under 1 MB: '+path)
        raw = base64.b64decode(j['content'])
        check(git_sha(raw) == j['sha'], 'Git content hash mismatch: '+path)
        return raw

def reject_cache_link(path):
    try:
        info = path.lstat()
    except FileNotFoundError:
        return
    check(not stat.S_ISLNK(info.st_mode) and not (getattr(info, 'st_file_attributes', 0) & 0x400),
          'Unsafe cache reparse point: ' + str(path))


class PatchCache:
    """Verified immutable patch bytes only; the seed and row replay gates stay unchanged."""
    def __init__(self, state, entries, gh, commit):
        self.root = state / 'PatchCache'
        reject_cache_link(self.root)
        self.root.mkdir(exist_ok=True)
        reject_cache_link(self.root)
        self.entries = {e['path']: e for e in entries}
        self.gh, self.commit = gh, commit
        self.hits = self.downloads = 0

    def fetch(self, path):
        entry = self.entries[path]
        expected = entry['blob']
        check(HEX40.fullmatch(expected), 'Invalid cache identity')
        cached = self.root / (expected + '.json')
        reject_cache_link(self.root)
        reject_cache_link(cached)
        if cached.is_file():
            with cached.open('rb') as f:
                data = f.read(MAX_PATCH_BYTES + 1)
            if 0 < len(data) <= MAX_PATCH_BYTES and git_sha(data) == expected:
                self.hits += 1
                return data
        # A corrupt ordinary cache file never becomes evidence. Fetch the exact
        # immutable blob from the same frozen commit before replacing it.
        data = self.gh.fetch(path, self.commit)
        check(0 < len(data) <= MAX_PATCH_BYTES, 'Patch size exceeds the admitted bound')
        check(git_sha(data) == expected, 'Package Git blob mismatch: ' + entry['id'])
        reject_cache_link(self.root)
        reject_cache_link(cached)
        with tempfile.NamedTemporaryFile(dir=self.root, delete=False) as t:
            tmp = Path(t.name)
            t.write(data)
        try:
            tmp.replace(cached)
        finally:
            tmp.unlink(missing_ok=True)
        self.downloads += 1
        return data


def run(seed, state, gh):
    state.mkdir(parents=True,exist_ok=True)
    head = gh.head()
    reg = load(gh.fetch(REGISTRY,head)); entries = registry_check(reg)
    current = state/'current.json'
    old = load(current.read_bytes()) if current.exists() else None
    if old:
        previous = old['packages']
        repaired_previous = list(previous)
        old_s193 = {'id':'S193-fantine-book-07-chapter-09','path':'data/corpus-sync/patches/S193-fantine-book-07-chapter-09.json','blob':'e627af5d45131ed351e2e08bcc3a16a7751b86ec','rows':32}
        new_s193 = {'id':'S193R-fantine-book-07-chapter-09','path':'data/corpus-sync/patches/S193R-fantine-book-07-chapter-09.json','blob':'8d76ee02e279e6124b7b1e98f824d3e7127bef23','rows':32}
        # One pinned repair documented in the S194 audit. All other changes
        # to previous registry entries remain forbidden; replay from seed.
        for i, entry in enumerate(previous):
            if entry == old_s193 and i < len(entries) and entries[i] == new_s193:
                repaired_previous[i] = new_s193
        check(entries[:len(previous)] == repaired_previous, 'Registry history changed; review required')
        path = Path(old['archive'])
        if entries == previous and path.is_file() and file_sha(path) == old['archiveSha256']:
            return {'status':'up-to-date','archive':str(path),'packages':len(entries),'commit':head,'networkPatchDownloads':0,'cacheHits':0}
    raw,m,readme=read_archive(seed,expect_seed=True)
    cache=PatchCache(state,entries,gh,head)
    changed_rows,changed_books=apply_packages(raw,entries,cache.fetch)
    if entries:
        fingerprint=sha(dump(entries))[:24]
        dest=state/'Snapshots'/f'PGK-R376-review-{fingerprint}.zip'
        digest=write_snapshot(dest,raw,m,readme,entries)
    else:
        dest=seed; digest=BASE_SHA
    result={'status':'verified-review-candidate','archive':str(dest.resolve()),'archiveSha256':digest,'packages':entries,'commit':head,'changedRows':changed_rows,'changedBooks':changed_books,'networkPatchDownloads':cache.downloads,'cacheHits':cache.hits,'coverage':{'source':COUNTS[0],'aligned':COUNTS[1],'books':COUNTS[2]},'editorialCertification':False,'productionIntegrated':False,'checkedUtc':datetime.now(timezone.utc).isoformat()}
    atomic_json(current,result)
    return result

@contextmanager
def exclusive_run(state):
    # Hold a kernel-managed lock for the entire invocation. Never delete the
    # lock file: it is shared by scheduled and manually launched instances.
    lock_path = state / 'sync.lock'
    with lock_path.open('a+b') as f:
        f.seek(0, 2)
        if f.tell() == 0:
            f.write(b'\0'); f.flush()
        f.seek(0)
        if os.name == 'nt':
            import msvcrt
            acquire = lambda: msvcrt.locking(f.fileno(), msvcrt.LK_NBLCK, 1)
            release = lambda: msvcrt.locking(f.fileno(), msvcrt.LK_UNLCK, 1)
        else:
            import fcntl
            acquire = lambda: fcntl.flock(f.fileno(), fcntl.LOCK_EX | fcntl.LOCK_NB)
            release = lambda: fcntl.flock(f.fileno(), fcntl.LOCK_UN)
        try:
            acquire()
        except (OSError, BlockingIOError):
            yield False
            return
        try:
            yield True
        finally:
            f.seek(0); release()


def main():
    ap=argparse.ArgumentParser(description=__doc__)
    ap.add_argument('--seed',type=Path,required=True); ap.add_argument('--state',type=Path,required=True); ap.add_argument('--gh',default='gh')
    a=ap.parse_args()
    a.state.mkdir(parents=True,exist_ok=True)
    with exclusive_run(a.state.resolve()) as acquired:
        if not acquired:
            if sys.stdout is not None: print('PGK AutoSync: another update is already running.')
            return 0
        if sys.stdout is not None:
            print('PGK AutoSync: checking for updates...', flush=True)
        try:
            result=run(a.seed.resolve(),a.state.resolve(),GitHub(a.gh)); code=0
        except Exception as e:
            result={'status':'error','message':str(e),'checkedUtc':datetime.now(timezone.utc).isoformat()}; code=1
        atomic_json(a.state/'last-run.json',result)
        with (a.state/'sync.log').open('a',encoding='utf-8') as f: f.write(datetime.now(timezone.utc).isoformat()+' '+json.dumps(result,ensure_ascii=False)+'\n')
        if sys.stdout is not None: print(json.dumps(result,ensure_ascii=True))
        return code

if __name__ == '__main__': sys.exit(main())
