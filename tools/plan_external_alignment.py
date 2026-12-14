"""Read-only exact-source alignment proposals; never publish or certify Greek text."""
import argparse
import hashlib
import json
from collections import defaultdict
from pathlib import Path
import unicodedata
import zipfile


def require(ok, message):
    if not ok:
        raise ValueError(message)


def sha(raw):
    return hashlib.sha256(raw).hexdigest()


def norm(value):
    require(isinstance(value, str) and value.strip(), 'Missing source text')
    return ' '.join(unicodedata.normalize('NFC', value).split())


def draft_rows(root, spec, work):
    rel = spec['path']
    p = Path(rel)
    require(not p.is_absolute() and '..' not in p.parts and '\\' not in rel
            and p.parts[:2] == ('data', 'translation-staging'), 'Invalid draft path')
    raw = (root / p).read_bytes()
    require(sha(raw) == spec['sha256'], 'Draft hash mismatch: ' + rel)
    draft = json.loads(raw)
    require(draft['work'] == work, 'Draft work mismatch')
    sections = draft.get('sections', [draft])
    rows = {}
    for i, section in enumerate(sections):
        for row in section['rows']:
            key = (i, row['sourceLine'])
            require(key not in rows and isinstance(row['el'], str) and row['el'].strip(),
                    'Duplicate draft row or empty Greek')
            rows[key] = row['el']
    witnesses = {}
    for witness in spec['witnesses']:
        key = (witness['sectionIndex'], witness['sourceLine'])
        require(key in rows and key not in witnesses, 'Unknown or duplicate witness row')
        require(isinstance(witness['sourceUrl'], str) and witness['sourceUrl'].startswith('https://'),
                'Missing source URL')
        norm(witness['source'])
        witnesses[key] = witness
    return [(rel, key, el, witnesses.get(key)) for key, el in rows.items()]


def propose(book, lang, rows):
    blocks = book['blocks']
    ids = [b['id'] for b in blocks]
    require(len(ids) == len(set(ids)), 'Duplicate canonical IDs')
    require(lang != 'el' and bool(lang), 'Invalid original language')
    index = defaultdict(list)
    for i, b in enumerate(blocks):
        if (b.get(lang) or '').strip():
            index[norm(b[lang])].append(i)
    proposals, unresolved = [], []
    for path, key, el, witness in rows:
        ref = {'draft': path, 'sectionIndex': key[0], 'sourceLine': key[1]}
        if witness is None:
            unresolved.append({**ref, 'reason': 'missing-source-witness'})
            continue
        matches = index.get(norm(witness['source']), [])
        if len(matches) != 1:
            unresolved.append({**ref, 'reason': 'ambiguous-source' if matches else 'source-differs-or-segmentation'})
            continue
        i = matches[0]
        b = blocks[i]
        if (b.get('el') or '').strip():
            unresolved.append({**ref, 'reason': 'existing-Greek', 'canonicalId': b['id']})
            continue
        proposals.append({**ref, 'canonicalId': b['id'], 'source_sha256': sha(b[lang].encode('utf-8')),
                          'el': el, 'position': i, 'sourceUrl': witness['sourceUrl']})
    positions = [p['position'] for p in proposals]
    # Reject the entire candidate batch if unique source matches conflict in order.
    conflict = any(b <= a for a, b in zip(positions, positions[1:]))
    if conflict:
        unresolved.extend({**p, 'reason': 'non-monotonic-or-duplicate-target'} for p in proposals)
        proposals = []
    missing = [b['id'] for b in blocks if (b.get(lang) or '').strip() and not (b.get('el') or '').strip()]
    proposed_ids = {p['canonicalId'] for p in proposals}
    return {'proposals': proposals, 'unresolved': unresolved, 'remainingCanonicalIds': [i for i in missing if i not in proposed_ids],
            'missingCanonicalBlocks': len(missing), 'orderConflict': conflict,
            'autoApply': False, 'editorialCertification': False}


def main():
    from tools.consolidate_recovery import verify_text_input, reconcile
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--base', required=True, type=Path)
    parser.add_argument('--witness', required=True, type=Path)
    parser.add_argument('--output', required=True, type=Path)
    parser.add_argument('--repo-root', type=Path, default=Path('.'))
    args = parser.parse_args()
    require(not args.output.exists(), 'Refusing to overwrite an existing report')
    root = args.repo_root.resolve()
    pinned = json.loads((root / 'data/consolidated-manifest.json').read_bytes())
    cert = json.loads((root / 'data/transfer-certification-r180-final.json').read_bytes())
    with args.base.open('rb') as f:
        archive_sha = hashlib.file_digest(f, 'sha256').hexdigest()
    require(pinned['corpus'] == cert['revision'] and archive_sha in
            {cert['publishedSha256'][k] for k in ('PGK-R180-data.zip', 'PGK-R180-translations.zip')}, 'Unverified base archive')
    witness = json.loads(args.witness.read_bytes())
    work = witness['work']
    require(work in ('lupin/sholmes.json', 'lupin/bouchon.json', 'lupin/cercueils.json'), 'Unsupported work')
    specs = witness['drafts']
    require(specs and len({s['path'] for s in specs}) == len(specs), 'Empty or duplicate drafts')
    rows = [r for s in specs for r in draft_rows(root, s, work)]
    with zipfile.ZipFile(args.base) as z:
        verify_text_input(z, pinned)
        _, _, _, changed, rev, _, _ = reconcile(z, root, pinned)
        def read(name):
            return json.loads(changed[name] if name in changed else z.read(name))
        index = read('wpf-index.json')
        lang = next(w['OriginalLanguage'] for w in index['Works'] if w['Path'] == work)
        report = propose(read(work), lang, rows)
    report.update(work=work, baseRevision=rev, archiveSha256=archive_sha,
                  witnessSha256=sha(args.witness.read_bytes()), sourceWitnessAuthenticityVerified=False,
                  canonicalAlignmentVerified=False, appliedBlocks=0)
    with args.output.open('x', encoding='utf-8') as f:
        json.dump(report, f, ensure_ascii=False, indent=2)
        f.write('\n')


if __name__ == '__main__':
    main()
