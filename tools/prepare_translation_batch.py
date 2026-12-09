"""Prepare one bounded, ordered packet of untranslated originals from a verified corpus.
No machine translation, no modification of existing text, no full archive duplication.
"""
import hashlib
import json
from pathlib import Path
import zipfile
import argparse

from tools.apply_translation_queue import apply, digest, dump, require


def prepare(z, pinned, changed, revision, max_blocks=1000, max_chars=36000):
    require(max_blocks > 0 and max_chars > 0, 'Invalid batch limits')

    def read(name):
        if name in changed:
            return json.loads(changed[name])
        raw = z.read(name)
        require(name in pinned['files'] and digest(raw) == pinned['files'][name],
                f'Base hash mismatch: {name}')
        return json.loads(raw)

    index = read('wpf-index.json')
    options = []
    for w in index['Works']:
        name = w.get('Path', '')
        lang = w.get('OriginalLanguage')
        total, aligned = w.get('OriginalBlocks', 0), w.get('GreekAligned', 0)
        status = str(w.get('Status', '')).lower()
        if (not lang or lang == 'el' or not name.endswith('.json') or
                name.count('/') != 1 or name not in pinned['files'] or total <= aligned):
            continue
        if status in {'blocked', 'restricted', 'copyright', 'unavailable'}:
            continue
        options.append((aligned == 0, total-aligned, name, lang, total, aligned))
    for _, remaining, name, lang, total, aligned in sorted(options):
        book = read(name)
        missing = [b for b in book['blocks'] if (b.get(lang) or '').strip()
                   and not (b.get('el') or '').strip()]
        require(len(missing) == remaining, f'Missing-block count mismatch: {name}')
        require(len({b['id'] for b in missing}) == len(missing), 'Duplicate source IDs')
        rows, chars = [], 0
        for b in missing:
            source = b[lang]
            if rows and (len(rows) >= max_blocks or chars + len(source) > max_chars):
                break
            rows.append({'id': b['id'], 'source': source})
            chars += len(source)
        if not rows:
            continue
        hashes = '\n'.join(r['id'] + ':' + digest(r['source'].encode()) for r in rows)
        return {
            'baseRevision': revision,
            'work': name,
            'sourceLanguage': lang,
            'sourceRangeSha256': digest(hashes.encode()),
            'translatedSourceBlocks': aligned,
            'totalSourceBlocks': total,
            'remainingSourceBlocks': remaining,
            'batchBlocks': len(rows),
            'sourceCharacters': chars,
            'nextUntranslatedIdAfterBatch': missing[len(rows)]['id'] if len(rows) < remaining else None,
            'blocks': rows,
        }
    return {'baseRevision': revision, 'work': None, 'batchBlocks': 0, 'blocks': []}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--base', required=True, type=Path)
    parser.add_argument('--output', type=Path, default=Path('data/next-translation-batch.json'))
    args = parser.parse_args()
    pinned = json.loads(Path('data/consolidated-manifest.json').read_text())
    q = json.loads(Path('data/translation-queue.json').read_text())
    require(q['baseRevision'] == pinned['corpus'], 'Queue base mismatch')
    patches = [json.loads(Path(p).read_text()) for p in q['patches']]
    with zipfile.ZipFile(args.base) as z:
        changed, revision, _ = apply(z, pinned, patches)
        require(revision == q['workingRevision'], 'Queue revision mismatch')
        packet = prepare(z, pinned, changed, revision)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_bytes(dump(packet))
    print('NEXT', revision, packet.get('work'), packet['batchBlocks'])


if __name__ == '__main__':
    main()
