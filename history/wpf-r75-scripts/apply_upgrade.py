"""Verified offline assembly of baseline and cumulative WPF upgrade into a NEW directory."""
import argparse, hashlib, json, pathlib, shutil, tempfile, zipfile, stat, re, unicodedata

def hash_file(path):
    with open(path,'rb') as f: return hashlib.file_digest(f,'sha256').hexdigest()

def checked_members(z):
    # Apply Windows path semantics even when the assembly runs on Linux.
    nodes={}; explicit=set(); reserved=re.compile(r'^(CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³])(?:\.|$)',re.I)
    for info in z.infolist():
        name=info.filename; parts=name.rstrip('/').split('/')
        if not name or any(not part or part in ('.','..') or part.endswith((' ','.')) or reserved.match(part) or any(ord(c)<32 or c in '<>:"\\|?*' for c in part) for part in parts):
            raise ValueError(f'Unsafe Windows ZIP member: {name}')
        mode=info.external_attr>>16
        if stat.S_ISLNK(mode) or (stat.S_IFMT(mode) not in (0,stat.S_IFREG,stat.S_IFDIR)) or info.flag_bits&1:
            raise ValueError(f'Unsupported ZIP member: {name}')
        for i in range(1,len(parts)+1):
            path='/'.join(parts[:i]); key=unicodedata.normalize('NFC',path).casefold(); directory=i<len(parts) or info.is_dir()
            if key in nodes and nodes[key]!=(path,directory):raise ValueError(f'Windows path collision: {name}')
            nodes[key]=(path,directory)
        if key in explicit:raise ValueError(f'Duplicate ZIP member: {name}')
        explicit.add(key)
        yield info

def validate_overlay(base,upgrade):
    # Exact-name replacement is permitted; alternate case, aliases and file/directory conflicts are not.
    nodes={}
    for info in [*base,*upgrade]:
        parts=info.filename.rstrip('/').split('/')
        for i in range(1,len(parts)+1):
            path='/'.join(parts[:i]);key=unicodedata.normalize('NFC',path).casefold();directory=i<len(parts) or info.is_dir()
            if key in nodes and nodes[key]!=(path,directory):raise ValueError(f'Overlay path collision: {info.filename}')
            nodes[key]=(path,directory)

def main():
    ap=argparse.ArgumentParser(description=__doc__)
    ap.add_argument('base',type=pathlib.Path);ap.add_argument('upgrade',type=pathlib.Path);ap.add_argument('destination',type=pathlib.Path);args=ap.parse_args()
    target=args.destination.resolve()
    if target.exists(): raise SystemExit('Choose a new destination; existing files are never overwritten.')
    target.parent.mkdir(parents=True,exist_ok=True)
    with zipfile.ZipFile(args.upgrade) as up,zipfile.ZipFile(args.base) as base:
        members=list(checked_members(up));original=list(checked_members(base))
        validate_overlay(original,members)
        manifest=json.loads(up.read('WPF-UPGRADE-MANIFEST.json'))
        if hash_file(args.base)!=manifest['baseSha256']:raise SystemExit('Wrong base SHA-256; obtain the original R54 baseline.')
        expected=manifest['files'];actual={m.filename for m in members if not m.is_dir() and m.filename!='WPF-UPGRADE-MANIFEST.json'}
        if set(expected)!=actual:raise SystemExit('Upgrade manifest file set mismatch.')
        for name,digest in expected.items():
            with up.open(name) as f:
                if hashlib.file_digest(f,'sha256').hexdigest()!=digest:raise SystemExit(f'Upgrade hash mismatch: {name}')
        temp=pathlib.Path(tempfile.mkdtemp(prefix=target.name+'-staging-',dir=target.parent))
        try:
            base.extractall(temp,original);up.extractall(temp,members)
            for name,digest in expected.items():
                if hash_file(temp/name)!=digest:raise SystemExit(f'Assembled hash mismatch: {name}')
            # Rename on same filesystem, keeping baseline and any existing deployment intact.
            if target.exists():raise FileExistsError(target)
            temp.rename(target)
        finally:
            if temp.exists():shutil.rmtree(temp)
    print(f'PASS: verified baseline and {len(expected)} upgrade files; assembled {target}')
if __name__=='__main__':main()
