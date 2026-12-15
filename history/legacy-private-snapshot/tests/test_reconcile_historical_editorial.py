import unittest
from tools.reconcile_historical_editorial import plan, sha, WORK, BOOK_SHA


def correction(before='old', after='new', source='source'):
    return {'work': WORK, 'blockId': 'a', 'before': before, 'after': after, 'sourceFragment': source, 'oldSha256': sha(before)}


def ledger(*rows):
    return {'work': WORK, 'rows': list(rows)}


def book(greek='old', source='source'):
    return {'blocks': [{'id': 'a', 'fr': source, 'el': greek}]}


def packet(ident='b', before='old', after='new'):
    return {'work': WORK, 'canonicalBase': 'R260', 'canonicalMemberSha256': BOOK_SHA, 'reviewedHistoricalRows': 1, 'correctedHistoricalRows': int(before != after), 'rows': [{'id': ident, 'sourceSha256': sha('source'), 'historicalGreekSha256': sha(before), 'proposedGreekSha256': sha(after), 'proposedEl': after, 'changed': before != after}]}


class HistoricalReplayTests(unittest.TestCase):
    def test_exact(self):
        self.assertEqual(plan(book(), ledger(correction()), [])[0], {'a': 'new'})
    def test_current(self):
        self.assertEqual(plan(book('new'), ledger(correction()), [])[1][0]['status'], 'already-current')
    def test_newer_greek(self):
        self.assertEqual(plan(book('newer'), ledger(correction()), [])[1][0]['status'], 'greek-conflict')
    def test_source(self):
        self.assertEqual(plan(book(source='different'), ledger(correction()), [])[1][0]['status'], 'source-mismatch')
    def test_chain(self):
        self.assertEqual(plan(book('new'), ledger(correction(), correction('new', 'final')), [])[0], {'a': 'final'})
    def test_bad_chain(self):
        self.assertEqual(plan(book(), ledger(correction(), correction('other', 'final')), [])[1][0]['status'], 'historical-chain-conflict')
    def test_overlap(self):
        with self.assertRaises(ValueError):
            plan(book(), ledger(correction()), [packet('a')])
    def test_candidate(self):
        self.assertEqual(plan(book(), ledger(), [packet('a')])[0], {'a': 'new'})
    def test_unchanged(self):
        self.assertEqual(plan(book(), ledger(), [packet('a','old','old')])[1][0]['status'], 'already-current')
    def test_missing(self):
        self.assertEqual(plan(book(), ledger(), [packet()])[1][0]['status'], 'missing-id')


if __name__ == '__main__':
    unittest.main()
