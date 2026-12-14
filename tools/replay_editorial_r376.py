"""Apply historical Greek edits after canonical recovery, without publishing.
Input is either exact pinned R260 archive. Output is a new local review directory.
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


def overlay(raw, ledger, candidates, expected_book_hash=BOOK_SHA):
    """Change only Greek strings and their book hash; counts stay unchanged."""
    before = raw[WORK]
    require(digest(before) == expected_book_hash, 'Historical work differs from pinned base')
    book = json.loads(before)
    inv = json.loads(raw['wpf-inventory.json'])
    require(inv['BookHashes'][WORK] == digest(before), 'Input inventory hash mismatch')
    edits, decisions = plan(book, ledger, candidates)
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


def archive_kind(base, pinned, text_sha, allow_member_verified=False):
    with base.open('rb') as f:
        actual = hashlib.file_digest(f, 'sha256').hexdigest()
    if actual == pinned['sha256']:
        require(base.stat().st_size == pinned['bytes'], 'Wrong full R260 size')
        return 'full'
    if actual == text_sha:
        return 'text'
    require(allow_member_verified, 'Wrong R260 archive SHA256')
    # The caller must independently verify every pinned text member before use.
    return 'member-verified-text'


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

def run(root, base, output, allow_member_verified=False):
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
    candidates = [json.loads(p.read_text(encoding='utf-8')) for p in sorted((root / 'data/editorial-certification/base-candidates').glob('E003-S*-barre-*.json'))]
    roadmap = json.loads((root / 'data/editorial-certification/E003-GIGA10-plan.json').read_text(encoding='utf-8'))
    # Accept only the two exact published R260 assets. A text-only replay
    # verifies the complete literary corpus but cannot certify artwork or installer.
    kind = archive_kind(base, pinned, roadmap['verifiedBase']['archiveSha256'], allow_member_verified)
    preflight = roadmap['basePhasePreflight']
    expected_candidates = preflight['cumulativeHistoricalReviewedRows']
    expected_corrections = preflight['reconciliation']['ledgerUniqueIds']
    require(len({r['blockId'] for r in ledger['rows']}) == expected_corrections and sum(len(p['rows']) for p in candidates) == expected_candidates, 'Historical scope mismatch')
    require(expected_candidates + expected_corrections == preflight['reconciliation']['uniqueIds'], 'Roadmap unique count mismatch')
    with zipfile.ZipFile(base) as archive:
        names = verify_text_input(archive, pinned)
        require((set(archive.namelist()) == set(pinned['files'])) == (kind == 'full'), 'Archive kind mismatch')
        _, _, _, recovered, rev, count, counts = reconcile(archive, root, pinned)
        require(rev == 'R376' and count == target['pendingRecoveryBlocks'], 'Incomplete recovery replay')
        raw = {name: recovered[name] if name in recovered else archive.read(name) for name in names}
        before = verify_books(raw)
        require_target(before['originalBlocks'], before['alignedGreekBlocks'], target)
        edited, decisions = overlay(raw, ledger, candidates)
        require(len(decisions) == expected_candidates + expected_corrections, 'Historical decision count mismatch')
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
    report = {'revision': rev, 'recoveryRowsVerified': count, 'coverage': before, 'historicalDecisions': summary, 'decisions': decisions, 'archiveKind': kind, 'originalReleaseArchiveVerified': kind != 'member-verified-text', 'textCorpusVerifiedLocally': True, 'applicationCorpusVerifiedLocally': kind == 'full', 'productionPublished': False, 'editorialCertification': False}
    (output / 'editorial-replay-report.json').write_bytes(dump(report))
    return report


if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('--root', type=Path, default=Path(__file__).resolve().parents[1])
    p.add_argument('--base', required=True, type=Path)
    p.add_argument('--output', required=True, type=Path)
    p.add_argument('--member-verified-text', action='store_true', help='Accept a reconstructed text ZIP only after exact pinned member validation')
    a = p.parse_args()
    print(json.dumps(run(a.root, a.base, a.output, a.member_verified_text)['historicalDecisions']))
