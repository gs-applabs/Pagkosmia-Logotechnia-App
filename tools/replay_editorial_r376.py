"""Apply historical Greek edits after canonical recovery, without publishing.
Input is an exact pinned R260 archive or explicitly admitted, member-verified text reconstructed from an installation. Output is a new local review directory.
"""
import argparse
import copy
import hashlib
import json
from pathlib import Path
import zipfile

from tools.reconcile_historical_editorial import WORK, BOOK_SHA, plan
from tools.apply_translation_queue import safe_name


def digest(raw):
    return hashlib.sha256(raw).hexdigest()


def dump(obj):
    return (json.dumps(obj, ensure_ascii=False, indent=2) + '\n').encode('utf-8')


def require(ok, message):
    if not ok:
        raise ValueError(message)


def overlay(raw, ledger, candidates, expected_book_hash=BOOK_SHA, allow_ledger_overlap=False):
    """Change only Greek strings and their book hash; counts stay unchanged."""
    before = raw[WORK]
    require(digest(before) == expected_book_hash, 'Historical work differs from pinned base')
    book = json.loads(before)
    inv = json.loads(raw['wpf-inventory.json'])
    require(inv['BookHashes'][WORK] == digest(before), 'Input inventory hash mismatch')
    edits, decisions = plan(book, ledger, candidates, allow_ledger_overlap=allow_ledger_overlap)
    result = copy.deepcopy(book)
    for block in result['blocks']:
        if block['id'] in edits:
            block['el'] = edits[block['id']]
    # Reverse the changed Greek fields and independently compare all other data.
    checked = copy.deepcopy(result)
    for old, new in zip(book['blocks'], checked['blocks'], strict=True):
        if old['id'] in edits:
            require(bool(old['el'].strip()) and bool(new['el'].strip()), 'Greek coverage changed')
            new['el'] = old['el']
    require(checked == book, 'Non-Greek content changed')
    out = dict(raw)
    if edits:
        out[WORK] = dump(result)
        inv['BookHashes'][WORK] = digest(out[WORK])
        out['wpf-inventory.json'] = dump(inv)
    return out, decisions


def archive_kind(base, pinned, text_sha, allow_installed_text=False):
    with base.open('rb') as f:
        actual = hashlib.file_digest(f, 'sha256').hexdigest()
    if actual == pinned['sha256']:
        require(base.stat().st_size == pinned['bytes'], 'Wrong full R260 size')
        return 'full'
    if actual == text_sha:
        return 'text'
    require(allow_installed_text, 'Wrong R260 archive SHA256')
    # Never trust a reconstructed ZIP's own manifest alone. Every text member
    # must match the independent pinned R260 manifest, and the set is exact.
    from tools.consolidate_recovery import verify_text_input
    with zipfile.ZipFile(base) as archive:
        verify_text_input(archive, pinned)
        require('TRANSLATIONS-MANIFEST.json' in archive.namelist(), 'Expected reconstructed text archive')
    return 'installed-text'


def archive_digest(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def verify_archive(path, manifest, stage):
    require(path.stat().st_size==manifest["bytes"] and archive_digest(path)==manifest["sha256"],"Archive SHA-256 or size mismatch")
    require(not stage.exists(),"Staging path already exists")
    stage.mkdir(parents=True)
    with zipfile.ZipFile(path) as z:
        names=z.namelist()
        require(len(names)==len(set(names)) and set(names)==set(manifest["files"]),"Archive member set mismatch")
        for name,expected in manifest["files"].items():
            safe_name(name)
            dest=stage/name
            require(dest.resolve().is_relative_to(stage.resolve()),"Unsafe archive member")
            raw=z.read(name)
            require(digest(raw)==expected,"Archive member hash mismatch: "+name)
            dest.parent.mkdir(parents=True,exist_ok=True)
            dest.write_bytes(raw)
            require(digest(dest.read_bytes())==expected,"Staged member mismatch: "+name)

def historical_scope(ledger, by_path, preflight):
    """Preserve the pinned historical baseline; count later candidates by union."""
    ledger_ids = {r['blockId'] for r in ledger['rows']}
    baseline_paths = preflight['paths']
    require(len(baseline_paths) == len(set(baseline_paths)) and all(p in by_path for p in baseline_paths), 'Missing historical baseline packet')
    baseline_ids = [r['id'] for p in baseline_paths for r in by_path[p]['rows']]
    require(len(ledger_ids) == preflight['reconciliation']['ledgerUniqueIds'], 'Historical ledger scope mismatch')
    require(len(baseline_ids) == len(set(baseline_ids)) == preflight['cumulativeHistoricalReviewedRows'], 'Historical baseline count mismatch')
    require(len(ledger_ids | set(baseline_ids)) == preflight['reconciliation']['uniqueIds'], 'Roadmap unique count mismatch')
    all_ids = [r['id'] for p in by_path.values() for r in p['rows']]
    candidate_ids = set(all_ids)
    require(len(all_ids) == len(candidate_ids), 'Duplicate candidate IDs')
    return {'ledgerUniqueIds': len(ledger_ids), 'candidateUniqueIds': len(candidate_ids),
            'overlappingIds': len(ledger_ids & candidate_ids),
            'uniqueIds': len(ledger_ids | candidate_ids)}


def run(root, base, output, allow_installed_text=False):
    from tools.consolidate_recovery import reconcile, verify_text_input, write_text_archive
    from tools.materialize_text_corpus import verify_books, write_tree
    from tools.corpus_coverage import require_target
    from tools.verify_application_corpus import verify
    from tools.apply_translation_queue import publish

    root, base, output = root.resolve(), base.resolve(), output.resolve()
    require(not output.exists() and not output.is_relative_to(root), 'Use a new output directory outside checkout')
    pinned = json.loads((root / 'data/consolidated-manifest.json').read_text(encoding='utf-8'))
    target = json.loads((root / 'data/application-integration-target.json').read_text(encoding='utf-8'))
    require(pinned['corpus'] == 'R260' and target['revision'] == 'R376', 'Unexpected revision')
    ledger = json.loads((root / 'data/recovered-history/barre/editorial-changes.json').read_text(encoding='utf-8'))
    candidate_paths = sorted((root / 'data/editorial-certification/base-candidates').glob('E003-S*-barre-*.json'))
    by_path = {p.relative_to(root).as_posix(): json.loads(p.read_text(encoding='utf-8')) for p in candidate_paths}
    candidates = list(by_path.values())
    roadmap = json.loads((root / 'data/editorial-certification/E003-GIGA10-plan.json').read_text(encoding='utf-8'))
    # Reconstructed text is explicitly opted in and verified against the same
    # pinned members. It never certifies the original release ZIP or artwork.
    kind = archive_kind(base, pinned, roadmap['verifiedBase']['archiveSha256'], allow_installed_text)
    scope = historical_scope(ledger, by_path, roadmap['basePhasePreflight'])
    with zipfile.ZipFile(base) as archive:
        names = verify_text_input(archive, pinned)
        require((set(archive.namelist()) == set(pinned['files'])) == (kind == 'full'), 'Archive kind mismatch')
        _, _, _, recovered, rev, count, counts = reconcile(archive, root, pinned)
        require(rev == 'R376' and count == target['pendingRecoveryBlocks'], 'Incomplete recovery replay')
        raw = {name: recovered[name] if name in recovered else archive.read(name) for name in names}
        before = verify_books(raw)
        require_target(before['originalBlocks'], before['alignedGreekBlocks'], target)
        edited, decisions = overlay(raw, ledger, candidates, allow_ledger_overlap=True)
        require(len(decisions) == scope['uniqueIds'], 'Historical decision count mismatch')
        require(verify_books(edited) == before, 'Coverage changed by editorial overlay')
        merged = dict(recovered)
        merged.update({name: value for name, value in edited.items() if value != raw[name]})
    output.mkdir(parents=True, exist_ok=False)
    verified = output / 'verified-data'
    if kind == 'full':
        publish(base, pinned, merged, rev, output)
        manifest = json.loads((output / 'consolidated-manifest-r376.json').read_text(encoding='utf-8'))
        verify_archive(output / manifest['asset'], manifest, verified)
    else:
        with zipfile.ZipFile(base) as archive:
            path = write_text_archive(archive, pinned, merged, rev, output)
        with zipfile.ZipFile(path) as check:
            actual = {name: check.read(name) for name in names}
        require(actual == edited, 'Text archive readback mismatch')
        write_tree(verified, actual)
    evidence = verify(root, verified)
    require(evidence['exactRecoveryBlocksVerified'] == count, 'Recovery readback mismatch')
    require((verified / WORK).read_bytes() == edited[WORK], 'Historical work readback mismatch')
    summary = {s: sum(d['status'] == s for d in decisions) for s in sorted({d['status'] for d in decisions})}
    report = {'revision': rev, 'recoveryRowsVerified': count, 'coverage': before, 'historicalDecisions': summary, 'decisions': decisions, 'archiveKind': kind, 'originalReleaseArchiveVerified': kind != 'installed-text', 'historicalScope': scope, 'textCorpusVerifiedLocally': True, 'applicationCorpusVerifiedLocally': kind == 'full', 'productionPublished': False, 'editorialCertification': False}
    (output / 'editorial-replay-report.json').write_bytes(dump(report))
    return report


if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('--root', type=Path, default=Path(__file__).resolve().parents[1])
    p.add_argument('--base', required=True, type=Path)
    p.add_argument('--output', required=True, type=Path)
    p.add_argument('--allow-installed-text', action='store_true', help='Accept only a reconstructed text ZIP with every member matching the independent R260 manifest')
    a = p.parse_args()
    print(json.dumps(run(a.root, a.base, a.output, a.allow_installed_text)['historicalDecisions']))
