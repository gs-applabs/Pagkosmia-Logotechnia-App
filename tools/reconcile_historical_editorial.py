"""Stage historical Barre-y-va editorial changes against the exact R260 book.
No production publication, corpus-wide metadata changes, or editorial certification.
"""
import argparse
import hashlib
import json
from pathlib import Path
import zipfile

WORK = 'lupin/barre.json'
BASE_SHA = '95f8c9ba1c6e2c15f86b70544c8aba87c29ce949454ee4f07974f50ef10f12f7'
BOOK_SHA = '8045344e8d01cd4911017015610406f6b4af0f299752f835e3e86d0cd62f14ea'


def sha(text):
    return hashlib.sha256(text.encode('utf-8')).hexdigest()


def require(ok, message):
    if not ok:
        raise ValueError(message)


def plan(book, ledger, candidates, allow_ledger_overlap=False):
    blocks = {b['id']: b for b in book['blocks']}
    require(len(blocks) == len(book['blocks']), 'Duplicate canonical IDs')
    chains = {}
    require(ledger['work'] == WORK, 'Wrong historical ledger work')
    for r in ledger['rows']:
        require(r['work'] == WORK and sha(r['before']) == r['oldSha256'], 'Invalid historical correction')
        require(r['after'].strip() and r['sourceFragment'].strip(), 'Empty historical correction')
        chains.setdefault(r['blockId'], []).append((sha(r['sourceFragment']), r['oldSha256'], sha(r['after']), r['after']))
    ledger_ids = set(chains)
    candidate_seen = set()
    overlapping_conflicts = set()
    for packet in candidates:
        require(packet['work'] == WORK and packet['canonicalBase'] == 'R260' and packet['canonicalMemberSha256'] == BOOK_SHA, 'Wrong candidate scope')
        require(len(packet['rows']) == packet['reviewedHistoricalRows'], 'Candidate count mismatch')
        require(sum(bool(r['changed']) for r in packet['rows']) == packet['correctedHistoricalRows'], 'Candidate correction count mismatch')
        for r in packet['rows']:
            ident = r['id']
            require(ident not in candidate_seen, 'Duplicate candidate ID: ' + ident)
            candidate_seen.add(ident)
            require(r['proposedEl'].strip() and sha(r['proposedEl']) == r['proposedGreekSha256'], 'Invalid candidate payload')
            require(r['changed'] == (r['historicalGreekSha256'] != r['proposedGreekSha256']), 'Candidate changed flag mismatch')
            item = (r['sourceSha256'], r['historicalGreekSha256'], r['proposedGreekSha256'], r['proposedEl'])
            if ident in ledger_ids:
                require(allow_ledger_overlap, 'Overlapping historical ID: ' + ident)
                # Same-source, same-final wording is corroboration, not another
                # edit or credit. Divergent wording needs explicit review.
                if any(c[0] != item[0] for c in chains[ident]) or chains[ident][-1][2] != item[2]:
                    overlapping_conflicts.add(ident)
                continue
            chains[ident] = [item]
    decisions = []
    edits = {}
    for ident, chain in sorted(chains.items()):
        b = blocks.get(ident)
        status = 'source-mismatch'
        if b is None:
            status = 'missing-id'
        elif any(x[0] != sha(b.get('fr') or '') for x in chain):
            pass
        elif any(a[2] != z[1] for a, z in zip(chain, chain[1:])):
            status = 'historical-chain-conflict'
        elif ident in overlapping_conflicts:
            status = 'historical-review-conflict'
        elif not (b.get('el') or '').strip():
            status = 'missing-greek'
        else:
            current = sha(b['el'])
            if current == chain[-1][2]:
                status = 'already-current'
            elif current in {x[1] for x in chain}:
                edits[ident] = chain[-1][3]
                status = 'safe-staged-change'
            else:
                status = 'greek-conflict'
        decisions.append({'id': ident, 'status': status})
    return edits, decisions


def run(base, ledger_path, candidate_dir, output):
    with base.open('rb') as f:
        require(hashlib.file_digest(f, 'sha256').hexdigest() == BASE_SHA, 'Wrong R260 archive')
    with zipfile.ZipFile(base) as z:
        require(len(z.namelist()) == len(set(z.namelist())), 'Duplicate archive names')
        raw = z.read(WORK)
    require(hashlib.sha256(raw).hexdigest() == BOOK_SHA, 'Wrong R260 book')
    book = json.loads(raw)
    ledger = json.loads(ledger_path.read_text(encoding='utf-8'))
    paths = sorted(candidate_dir.glob('E003-S*-barre-*.json'))
    require(bool(paths), 'No historical candidates')
    packets = [json.loads(p.read_text(encoding='utf-8')) for p in paths]
    edits, decisions = plan(book, ledger, packets)
    for b in book['blocks']:
        if b['id'] in edits:
            b['el'] = edits[b['id']]
    counts = {s: sum(d['status'] == s for d in decisions) for s in sorted({d['status'] for d in decisions})}
    output.mkdir(parents=True, exist_ok=False)
    staged = output / 'barre.staged.json'
    staged.write_text(json.dumps(book, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
    require(json.loads(staged.read_text(encoding='utf-8')) == book, 'Staged readback mismatch')
    report = {'base': 'R260', 'work': WORK, 'inputBookSha256': BOOK_SHA, 'stagedBookSha256': hashlib.sha256(staged.read_bytes()).hexdigest(), 'uniqueHistoricalIds': len(decisions), 'counts': counts, 'decisions': decisions, 'canonicalCreditedRows': 0, 'productionPublished': False, 'editorialCertification': False}
    (output / 'report.json').write_text(json.dumps(report, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
    return report


if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('--base', required=True, type=Path)
    p.add_argument('--ledger', required=True, type=Path)
    p.add_argument('--candidates', required=True, type=Path)
    p.add_argument('--output', required=True, type=Path)
    a = p.parse_args()
    print(json.dumps(run(a.base, a.ledger, a.candidates, a.output)['counts']))
