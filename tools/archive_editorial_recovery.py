"""Preserve recovery inputs before retiring the active replay queue."""
import hashlib
import json
from pathlib import Path
import re
import subprocess

ACTIVE = Path('data/translation-recovery')
ARCHIVE = Path('data/editorial-certification/archived-patches')
PINS = Path('data/editorial-certification/E003-review-pins.json')
REVISION = re.compile(r'R[0-9]+\.json')


def blob_sha(raw):
    return hashlib.sha1(f'blob {len(raw)}\0'.encode('ascii') + raw).hexdigest()


def archive_plan(root, paths):
    """Validate the entire move before modifying the worktree."""
    root = Path(root)
    pins = json.loads((root / PINS).read_text(encoding='utf-8'))['patches'] if (root / PINS).is_file() else {}
    active = {p.stem: p for p in (root / ACTIVE).glob('R*.json') if REVISION.fullmatch(p.name)}
    archived = {p.stem: p for p in (root / ARCHIVE).glob('R*.json') if REVISION.fullmatch(p.name)}
    if active.keys() & archived.keys():
        raise ValueError('Duplicate active/archived recovery revision')
    for rev, expected in pins.items():
        p = active.get(rev) or archived.get(rev)
        if p is None or blob_sha(p.read_bytes()) != expected:
            raise ValueError('Missing or stale editorial pin: ' + rev)
    plan = []
    seen = set()
    for relative in paths:
        relative = Path(relative)
        if relative.parent != ACTIVE or not REVISION.fullmatch(relative.name) or relative.stem in seen:
            raise ValueError('Invalid or duplicate recovery path: ' + str(relative))
        seen.add(relative.stem)
        src = root / relative
        dst = root / ARCHIVE / relative.name
        if not src.is_file() or src.is_symlink() or dst.exists() or dst.is_symlink():
            raise ValueError('Unsafe recovery archive move: ' + str(relative))
        raw = src.read_bytes()
        if json.loads(raw)['revision'] != relative.stem:
            raise ValueError('Recovery revision mismatch: ' + relative.name)
        plan.append((relative, ARCHIVE / relative.name, raw))
    return plan


def archive_recovery(root, paths):
    root = Path(root)
    plan = archive_plan(root, paths)
    if plan:
        (root / ARCHIVE).mkdir(parents=True, exist_ok=True)
    for src, dst, raw in plan:
        subprocess.run(['git', 'mv', '--', src.as_posix(), dst.as_posix()], cwd=root, check=True)
        if (root / dst).read_bytes() != raw:
            raise ValueError('Recovery archive readback mismatch: ' + dst.name)
    return len(plan)
