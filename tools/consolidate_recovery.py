"""Reconcile queued and recovery drafts against the pinned source; never mutate the base.
Use --prepare-queue in a disposable CI checkout, --overlay on a staged build,
or --base with --output for a local consolidated ZIP. No external translator.
"""
import argparse
import copy
from contextlib import contextmanager, ExitStack
import hashlib
import json
from pathlib import Path
import re
import zipfile

try:
    from .apply_translation_queue import apply, digest, dump, require, safe_name, publish
except ImportError:
    from apply_translation_queue import apply, digest, dump, require, safe_name, publish

ROOT = Path(__file__).resolve().parents[1]

def load(path):
    return json.loads(path.read_text(encoding='utf-8'))

class DirectoryReader:
    def __init__(self, path):
        self.path = path
    def read(self, name):
        return (self.path / safe_name(name)).read_bytes()

def verify_text_input(z, pinned):
    required = {k for k in pinned['files'] if k.endswith('.json') or k == 'license.txt'}
    names = z.namelist()
    require(len(names) == len(set(names)), 'Duplicate ZIP members')
    require(set(names) in (required | {'TRANSLATIONS-MANIFEST.json', 'README.md'}, set(pinned['files'])), 'Archive file set mismatch')
    for name in required:
        require(digest(z.read(safe_name(name))) == pinned['files'][name], f'Base hash mismatch: {name}')
    if 'TRANSLATIONS-MANIFEST.json' in names:
        embedded = json.loads(z.read('TRANSLATIONS-MANIFEST.json'))
        require(embedded['revision'] == pinned['corpus'] and embedded['files'] == {k:pinned['files'][k] for k in required}, 'Text manifest mismatch')
    return required

def verify_base_archive(stream, pinned, text_lock):
    """Authenticate the compressed archive before parsing its ZIP directory."""
    require(text_lock["corpus"] == pinned["corpus"], "Translation archive lock revision mismatch")
    locks = {
        "full": (pinned["bytes"], pinned["sha256"]),
        "translations": (text_lock["bytes"], text_lock["sha256"]),
    }
    for size, sha in locks.values():
        require(isinstance(size, int) and size > 0 and
                isinstance(sha, str) and re.fullmatch(r"[a-f0-9]{64}", sha),
                "Malformed base archive lock")
    stream.seek(0, 2)
    size = stream.tell()
    candidates = [kind for kind, (length, _) in locks.items() if length == size]
    require(candidates, "Base archive compressed size mismatch")
    stream.seek(0)
    actual = hashlib.file_digest(stream, "sha256").hexdigest()
    matches = [kind for kind in candidates if locks[kind][1] == actual]
    require(len(matches) == 1, "Base archive SHA-256 mismatch or ambiguous identity")
    stream.seek(0)
    return actual, matches[0]


@contextmanager
def open_verified_base(path, pinned, root=ROOT):
    """Use one verified file handle for archive admission and member checks."""
    text_lock = load(root / "data/r260-translations-lock.json")
    with path.open("rb") as stream:
        archive_hash, kind = verify_base_archive(stream, pinned, text_lock)
        with zipfile.ZipFile(stream) as reader:
            names = verify_text_input(reader, pinned)
            require((set(reader.namelist()) == set(pinned["files"])) == (kind == "full"),
                    "Base archive format differs from pinned identity")
            yield reader, archive_hash, names


def reconcile(reader, root, pinned):
    q = load(root / 'data/translation-queue.json')
    require(q['baseRevision'] == pinned['corpus'], 'Queue base mismatch')
    require(len(q['patches']) == len(set(q['patches'])), 'Duplicate patch paths')
    official = []
    for path in q['patches']:
        require(re.fullmatch(r'data/translation-patches/R[0-9]+\.json', path), 'Invalid queue path')
        official.append(load(root / path))
    changed, rev, count = apply(reader, pinned, official)
    require(rev == q['workingRevision'], 'Queue revision mismatch')
    def read(name):
        raw = changed.get(name)
        if raw is None:
            raw = reader.read(name)
            require(digest(raw) == pinned['files'][name], f'Base hash mismatch: {name}')
        return json.loads(raw)
    counts = read('wpf-inventory.json')['Counts']
    require(counts['alignedGreekBlocks'] == q['alignedGreekBlocks'] and counts['originalBlocks'] == q['originalBlocks'], 'Queue count mismatch')
    recovered = []
    files = sorted((root / 'data/translation-recovery').glob('R*.json'), key=lambda p:int(p.stem[1:]))
    for path in files:
        p = load(path)
        require(path.stem == p['revision'] and p['baseRevision'] == rev and int(p['revision'][1:]) == int(rev[1:]) + 1, 'Recovery chain mismatch')
        name = safe_name(p['work'])
        require(name.count('/') == 1 and name.endswith('.json') and name in pinned['files'], 'Unknown recovery work')
        book = read(name)
        index = read('wpf-index.json')
        w = next(x for x in index['Works'] if x['Path'] == name)
        lang = w['OriginalLanguage']
        missing = [b for b in book['blocks'] if (b.get(lang) or '').strip() and not (b.get('el') or '').strip()]
        edits = p['changes']
        require(edits and len(edits) <= len(missing), 'Invalid recovery size')
        rows = missing[:len(edits)]
        require([c['id'] for c in edits] == [b['id'] for b in rows], 'Recovery is not the next contiguous untranslated range')
        hashes = [digest(b[lang].encode('utf-8')) for b in rows]
        range_hash = digest('\n'.join(b['id']+':'+h for b,h in zip(rows,hashes)).encode('utf-8'))
        require(range_hash == p['sourceRangeSha256'], f'Recovery source range mismatch: {path.name}')
        patch = copy.deepcopy(p)
        for c,h in zip(patch['changes'],hashes):
            require(isinstance(c['el'],str) and c['el'].strip(), 'Empty recovery translation')
            require(c.get('source_sha256',h) == h, 'Recovery source hash mismatch')
            c['source_sha256'] = h
        # Minimal recovery drafts may omit editorial metadata. Derive only
        # absent fields from the verified canonical book and contiguous range.
        # Explicit metadata remains subject to apply()'s strict validation.
        if 'progress' not in patch:
            aligned = w['GreekAligned'] + len(edits)
            total = w['OriginalBlocks']
            patch['progress'] = {
                'round': patch['revision'],
                'scope': rows[0]['id'] + ' through ' + rows[-1]['id'],
                'translatedSourceBlocks': aligned,
                'totalSourceBlocks': total,
                'remainingSourceBlocks': total - aligned,
                'nextUntranslatedId': missing[len(edits)]['id'] if len(edits) < len(missing) else None,
                'notAnEditorialCertification': True,
            }
        if 'editorialNote' not in patch:
            patch['editorialNote'] = 'Μεταφραστικό προσχέδιο. Εκκρεμεί τελική φιλολογική επιμέλεια.'
        # All preceding expectedFiles were independently checked already. Derive only
        # the new expected output, then immediately reapply with every hash enforced.
        trial, newrev, _ = apply(reader, pinned, [patch], check_expected=False,
                                 initial_changed=changed, initial_revision=rev)
        touched = [name, name.split('/')[0]+'/catalogue.json', 'wpf-index.json', 'wpf-inventory.json']
        expected = {k:digest(trial[k]) for k in touched}
        require(patch.get('expectedFiles',expected) == expected, 'Existing recovery output hash mismatch')
        patch['expectedFiles'] = expected
        recovered.append(patch)
        checked, checked_rev, added = apply(reader, pinned, [patch],
                                            initial_changed=changed, initial_revision=rev)
        require(checked_rev == newrev and checked == trial, 'Recovery replay mismatch')
        changed, rev = checked, checked_rev
        count += added
    # Independently replay the entire chain once from the immutable base.
    replay, replay_rev, replay_count = apply(reader, pinned, official + recovered)
    require((replay, replay_rev, replay_count) == (changed, rev, count), 'Full replay mismatch')
    counts = read('wpf-inventory.json')['Counts']
    require(counts['originalBlocks'] == q['originalBlocks'], 'Original count changed')
    require(counts['alignedGreekBlocks'] == q['alignedGreekBlocks'] + sum(len(p['changes']) for p in recovered), 'Recovery count mismatch')
    return q, files, recovered, changed, rev, count, counts

def write_text_archive(z, pinned, changed, rev, output):
    names = verify_text_input(z, pinned)
    output.mkdir(parents=True, exist_ok=True)
    path = output / f'PGK-{rev}-translations.zip'
    hashes = {}
    with zipfile.ZipFile(path, 'w', zipfile.ZIP_DEFLATED, compresslevel=6) as dst:
        for name in sorted(names):
            raw = changed[name] if name in changed else z.read(name)
            dst.writestr(name, raw)
            hashes[name] = digest(raw)
        dst.writestr('TRANSLATIONS-MANIFEST.json', dump({'revision':rev,'repository':'gs-applabs/Pagkosmia-Logotechnia','files':hashes}))
        dst.writestr('README.md', f'# {rev} translations\nOriginals, Greek drafts, catalogues and metadata. No artwork bytes or app code. Editorial review pending.\n')
    with zipfile.ZipFile(path) as check:
        require(check.testzip() is None and all(digest(check.read(k)) == v for k,v in hashes.items()), 'Output verification failed')
    return path

def main():
    ap = argparse.ArgumentParser(description=__doc__)
    group = ap.add_mutually_exclusive_group(required=True)
    group.add_argument('--base', type=Path)
    group.add_argument('--overlay', type=Path)
    ap.add_argument('--repo-root', type=Path, default=ROOT)
    ap.add_argument('--output', type=Path, default=Path('translation-output'))
    ap.add_argument('--prepare-queue', action='store_true')
    ap.add_argument('--publish-full', action='store_true')
    args = ap.parse_args()
    root = args.repo_root.resolve()
    pinned = load(root / 'data/consolidated-manifest.json')
    require(not (args.overlay and (args.prepare_queue or args.publish_full)), 'Invalid overlay flags')
    with ExitStack() as stack:
        if args.overlay:
            reader = DirectoryReader(args.overlay)
        else:
            reader, _, _ = stack.enter_context(open_verified_base(args.base, pinned, root))
        q, files, recovered, changed, rev, n, counts = reconcile(reader, root, pinned)
        if args.overlay:
            # This must be a staged copy, not the user's installed library.
            for name, raw in changed.items():
                path = args.overlay / safe_name(name)
                tmp = path.with_suffix(path.suffix + '.tmp')
                tmp.write_bytes(raw)
                tmp.replace(path)
        elif args.prepare_queue:
            for p in recovered:
                relative = f'data/translation-patches/{p["revision"]}.json'
                target = root / relative
                require(not target.exists(), f'Normalized patch already exists: {relative}')
                target.write_bytes(dump(p))
                q['patches'].append(relative)
            if recovered:
                q.update(workingRevision=rev, alignedGreekBlocks=counts['alignedGreekBlocks'], publishRevision=rev)
                (root / 'data/translation-queue.json').write_bytes(dump(q))
        elif args.publish_full:
            publish(args.base, pinned, changed, rev, args.output)
        else:
            write_text_archive(reader, pinned, changed, rev, args.output)
        print(json.dumps({'revision':rev,'newBlocks':n,'recoveryPatches':len(recovered),'counts':counts},ensure_ascii=False))

if __name__ == '__main__':
    main()
