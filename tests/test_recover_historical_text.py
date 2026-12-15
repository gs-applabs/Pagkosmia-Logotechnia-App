import tempfile
import unittest
from pathlib import Path
from tools.recover_historical_text import assemble, run, git_blob

ROOT=Path(__file__).resolve().parents[1]

class HistoricalTextTests(unittest.TestCase):
    def test_real_public_packet_readback(self):
        works,report=assemble(ROOT)
        self.assertEqual(report['packets'],72)
        self.assertEqual(report['counts'],{'rows':5256,'paired':4151,'greekOnly':1105})
        self.assertEqual(len(works),4)
        self.assertEqual(len(works['lupin/retour.json']['rows']),749)
        self.assertEqual(len(works['lupin/theatre.json']['rows']),2263)
        self.assertFalse(report['canonicalAlignmentVerified'])
        self.assertFalse(report['editorialCertification'])
    def test_write_and_readback(self):
        with tempfile.TemporaryDirectory() as tmp:
            out=Path(tmp)/'workbooks'
            report=run(ROOT,out)
            self.assertEqual(len(report['workbookSha256']),4)
            self.assertTrue((out/'lupin/barre.json').is_file())
            with self.assertRaises(ValueError):
                run(ROOT,out)
    def test_all_historical_rows_bilingual(self):
        with tempfile.TemporaryDirectory() as tmp:
            out=Path(tmp)/'full'
            report=run(ROOT,out,include_recovered=True)
            self.assertEqual(report['counts'],{'rows':5256,'paired':5256,'greekOnly':0})
            self.assertEqual(report['baseCounts'],{'rows':5256,'paired':4151,'greekOnly':1105})
            self.assertEqual(report['exactRecovered'],1105)
            self.assertFalse(report['canonicalAlignmentVerified'])
            self.assertFalse(report['editorialCertification'])
    def test_git_hash(self):
        self.assertEqual(git_blob(b''),'e69de29bb2d1d6434b8b29ae775ad8c2e48c5391')

if __name__=='__main__':
    unittest.main()
