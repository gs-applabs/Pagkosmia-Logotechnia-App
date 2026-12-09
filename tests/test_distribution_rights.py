import tempfile
import unittest
from pathlib import Path
from tools.verify_distribution_rights import digest, verify
from tools.stage_editorial_data import safe

class DistributionRightsTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.file = self.root / "wpf-index.json"
        self.file.write_text("{}", encoding="utf-8")
        self.ledger = {"schema":1,"purpose":"public-distribution","approvedBy":"synthetic reviewer","files":{"wpf-index.json":{"sha256":digest(self.file),"basis":"original-authored","evidence":"synthetic fixture only"}}}
    def test_exact_approval(self):
        self.assertEqual(verify(self.root, self.ledger), 1)
    def test_changed_bytes(self):
        self.file.write_text("changed", encoding="utf-8")
        with self.assertRaises(ValueError): verify(self.root, self.ledger)
    def test_extra_file(self):
        (self.root / "unreviewed.txt").write_text("extra", encoding="utf-8")
        with self.assertRaises(ValueError): verify(self.root, self.ledger)
    def test_missing_approval(self):
        self.ledger["approvedBy"] = None
        with self.assertRaises(ValueError): verify(self.root, self.ledger)
    def test_unknown_rights(self):
        self.ledger["files"]["wpf-index.json"]["basis"] = None
        with self.assertRaises(ValueError): verify(self.root, self.ledger)
    def test_fixture_refused(self):
        (self.root / "CI-FIXTURE.txt").write_text("fixture", encoding="utf-8")
        with self.assertRaises(ValueError): verify(self.root, self.ledger)
    def test_unsafe_path(self):
        for name in ("../outside", "/absolute", "C:drive", "folder\\file"):
            with self.subTest(name=name), self.assertRaises(ValueError): safe(self.root, name)
