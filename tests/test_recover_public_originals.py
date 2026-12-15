import tempfile
import unittest
from pathlib import Path
from tools.recover_public_originals import matching_text, sha, run

ROOT=Path(__file__).resolve().parents[1]

class PublicOriginalRecoveryTests(unittest.TestCase):
    def test_exact_hash_only_and_join(self):
        parts=['«\u00a0Bonjour\u00a0!\u00a0»','Il parla.','Encore.']
        exact='« Bonjour ! »'
        joined='Il parla. Encore.'
        wrong=sha('Il parla!')
        self.assertEqual(matching_text(parts,{sha(exact),sha(joined),wrong}),{sha(exact):exact,sha(joined):joined})
    def test_actual_four_seed_rows(self):
        with tempfile.TemporaryDirectory() as tmp:
            report=run(ROOT,Path(tmp)/'recovered',offline=True)
            self.assertEqual((report['missingBefore'],report['exactRecovered'],report['unmatched']),(1105,4,1101))
            self.assertFalse(report['canonicalAlignmentVerified'])

if __name__=='__main__':
    unittest.main()
