import json
import unittest
import hashlib
import tempfile
import zipfile
from pathlib import Path
from tools.replay_editorial_r376 import overlay, digest, dump, WORK, archive_kind, historical_scope
from tools.reconcile_historical_editorial import sha


def inputs(greek='old'):
    book = {'id': 'barre', 'blocks': [{'id': 'a', 'fr': 'source', 'el': greek, 'kind': 'paragraph'}, {'id': 'b', 'fr': 'other', 'el': 'άλλο'}], 'cover': 'original.webp'}
    raw = dump(book)
    inventory = {'Counts': {'originalBlocks': 2, 'alignedGreekBlocks': 2}, 'BookHashes': {WORK: digest(raw)}}
    ledger = {'work': WORK, 'rows': [{'work': WORK, 'blockId': 'a', 'before': 'old', 'after': 'new', 'oldSha256': sha('old'), 'sourceFragment': 'source'}]}
    return {WORK: raw, 'wpf-inventory.json': dump(inventory), 'wpf-index.json': b'untouched'}, ledger


class ReplayTests(unittest.TestCase):
    def test_only_greek_and_hash(self):
        raw, ledger = inputs()
        out, d = overlay(raw, ledger, [], digest(raw[WORK]))
        self.assertEqual(d[0]['status'], 'safe-staged-change')
        self.assertEqual(json.loads(out[WORK])['blocks'][0]['el'], 'new')
        self.assertEqual(json.loads(out[WORK])['blocks'][1], json.loads(raw[WORK])['blocks'][1])
        self.assertEqual(json.loads(out[WORK])['cover'], 'original.webp')
        self.assertEqual(json.loads(out['wpf-inventory.json'])['BookHashes'][WORK], digest(out[WORK]))
        self.assertEqual(json.loads(out['wpf-inventory.json'])['Counts'], json.loads(raw['wpf-inventory.json'])['Counts'])
        self.assertEqual(out['wpf-index.json'], raw['wpf-index.json'])
    def test_conflict_no_mutation(self):
        raw, ledger = inputs('newer')
        out, d = overlay(raw, ledger, [], digest(raw[WORK]))
        self.assertEqual(out, raw)
        self.assertEqual(d[0]['status'], 'greek-conflict')
    def test_already_current(self):
        raw, ledger = inputs('new')
        out, d = overlay(raw, ledger, [], digest(raw[WORK]))
        self.assertEqual(out, raw)
        self.assertEqual(d[0]['status'], 'already-current')
    def test_wrong_base(self):
        raw, ledger = inputs()
        with self.assertRaises(ValueError):
            overlay(raw, ledger, [], 'bad')
    def test_wrong_inventory(self):
        raw, ledger = inputs()
        raw['wpf-inventory.json'] = dump({'BookHashes': {WORK: 'wrong'}})
        with self.assertRaises(ValueError):
            overlay(raw, ledger, [], digest(raw[WORK]))


class ArchiveKindTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.path = Path(self.tmp.name) / 'archive.zip'
        self.pinned = {'sha256': hashlib.sha256(b'full').hexdigest(), 'bytes': 4}
        self.text_sha = hashlib.sha256(b'text').hexdigest()

    def test_full(self):
        self.path.write_bytes(b'full')
        self.assertEqual(archive_kind(self.path, self.pinned, self.text_sha), 'full')

    def test_text(self):
        self.path.write_bytes(b'text')
        self.assertEqual(archive_kind(self.path, self.pinned, self.text_sha), 'text')

    def test_wrong_hash(self):
        self.path.write_bytes(b'wrong')
        with self.assertRaises(ValueError):
            archive_kind(self.path, self.pinned, self.text_sha)

    def test_reconstructed_text_requires_opt_in_and_exact_members(self):
        members = {'wpf-index.json': b'{}', 'license.txt': b'license'}
        self.pinned.update(corpus='R260', files={**{n: digest(v) for n,v in members.items()}, 'cover.webp': digest(b'art')})
        def build(index):
            with zipfile.ZipFile(self.path, 'w') as archive:
                archive.writestr('wpf-index.json', index)
                archive.writestr('license.txt', members['license.txt'])
                archive.writestr('TRANSLATIONS-MANIFEST.json', json.dumps({'revision':'R260','files':{n:digest(v) for n,v in members.items()}}))
                archive.writestr('README.md', 'reconstructed')
        build(b'{}')
        with self.assertRaises(ValueError):
            archive_kind(self.path, self.pinned, self.text_sha)
        self.assertEqual(archive_kind(self.path, self.pinned, self.text_sha, True), 'installed-text')
        build(b'tampered')
        with self.assertRaises(ValueError):
            archive_kind(self.path, self.pinned, self.text_sha, True)

    def test_wrong_full_size(self):
        self.path.write_bytes(b'full')
        self.pinned['bytes'] = 5
        with self.assertRaises(ValueError):
            archive_kind(self.path, self.pinned, self.text_sha)


class HistoricalScopeTests(unittest.TestCase):
    def test_preserve_baseline_and_count_union(self):
        ledger = {'rows': [{'blockId':'a'}, {'blockId':'a'}]}
        baseline = {'rows':[{'id':'b'}]}
        later = {'rows':[{'id':'a'},{'id':'c'}]}
        preflight = {'paths':['base'], 'cumulativeHistoricalReviewedRows':1,
                     'reconciliation':{'ledgerUniqueIds':1,'uniqueIds':2}}
        self.assertEqual(historical_scope(ledger, {'base':baseline,'later':later}, preflight),
                         {'ledgerUniqueIds':1,'candidateUniqueIds':3,'overlappingIds':1,'uniqueIds':3})
        with self.assertRaises(ValueError):
            historical_scope(ledger, {'later':later}, preflight)
        with self.assertRaises(ValueError):
            historical_scope(ledger, {'base':baseline,'later':{'rows':[{'id':'b'}]}}, preflight)


if __name__ == '__main__':
    unittest.main()
