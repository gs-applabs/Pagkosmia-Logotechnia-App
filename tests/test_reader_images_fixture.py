"""Verify the synthetic build never consumes the production visual registry."""
from pathlib import Path
import hashlib
import json
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch
from PIL import Image

from tools import reader_images

ROOT = Path(__file__).resolve().parents[1]


class ReaderImagesFixtureTests(unittest.TestCase):
    def test_exact_fixture_only(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            corpus, out = root / "corpus", root / "plates"
            subprocess.run([sys.executable, str(ROOT / "tests/make_ci_fixture.py"), "--out", str(corpus)], check=True)
            with patch.object(reader_images, "entries", side_effect=AssertionError("Production registry used")):
                reader_images.build_fixture(out, corpus)
            records = json.loads((out / "index.json").read_text(encoding="utf-8"))
            self.assertEqual(len(records), 2)
            self.assertEqual({r["Work"] for r in records}, {"cases/gold.json"})
            self.assertEqual({r["Role"] for r in records}, {"backcover", "interior"})
            self.assertEqual(len(list(out.glob("*.png"))), 2)
            expected = {"backcover": corpus / "covers/reader-back.png", "interior": corpus / "figures/plate.png"}
            for record in records:
                raw = expected[record["Role"]].read_bytes()
                self.assertEqual((out / record["File"]).read_bytes(), raw)
                self.assertEqual(record["File"], hashlib.sha256(raw).hexdigest() + ".png")
            anchor = next(r for r in records if r["Role"] == "interior")
            self.assertEqual(anchor["Anchor"], "p1")
            book = json.loads((corpus / "cases/gold.json").read_text(encoding="utf-8"))
            self.assertEqual(anchor["Hashes"], [hashlib.sha256(next(b["el"] for b in book["blocks"] if b["id"] == "p1").encode("utf-8")).hexdigest()])
            (corpus / "CI-FIXTURE.txt").unlink()
            with self.assertRaises(ValueError):
                reader_images.build_fixture(root / "denied", corpus)
            self.assertFalse((root / "denied").exists())


    def test_audit_deduplicates_files_not_references(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            vis = root / "data/visual-staging"
            vis.mkdir(parents=True)
            image = vis / "candidate.png"
            Image.new("RGB", (20, 30), "red").save(image)
            raw = image.read_bytes()
            item = {"work": "a.json", "role": "interior",
                    "repositoryPath": "data/visual-staging/candidate.png",
                    "sha256": hashlib.sha256(raw).hexdigest(), "dimensions": [20, 30]}
            with patch.object(reader_images, "ROOT", root), patch.object(reader_images, "VIS", vis), \
                 patch.object(reader_images, "entries", return_value=iter([item, dict(item, approved=False)])):
                report = reader_images.audit(root / "report")
            self.assertEqual(report["references"], 2)
            self.assertEqual(report["distinctFiles"], 1)
            self.assertEqual(report["verifiedFiles"], 1)
            self.assertEqual(report["repeatedReferences"], 1)
            self.assertEqual(report["roles"]["interior"]["explicit-false"], 1)
            self.assertEqual(report["roles"]["interior"]["unspecified"], 1)
            self.assertTrue(report["reviewPending"])
            self.assertFalse(list((root / "report").glob("*.png")))

    def test_audit_preserves_evidence_of_mismatch_and_missing(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            vis = root / "data/visual-staging"
            vis.mkdir(parents=True)
            Image.new("RGB", (20, 30), "red").save(vis / "candidate.png")
            item = {"work": "a.json", "role": "frontcover",
                    "repositoryPath": "data/visual-staging/candidate.png",
                    "sha256": "0"*64, "dimensions": [21, 30]}
            missing = dict(item, repositoryPath="data/visual-staging/absent.png")
            with patch.object(reader_images, "ROOT", root), patch.object(reader_images, "VIS", vis), \
                 patch.object(reader_images, "entries", return_value=iter([item, missing])):
                report = reader_images.audit(root / "report")
            self.assertEqual(report["filesWithIssues"], 2)
            self.assertEqual(report["verifiedFiles"], 0)
            self.assertEqual({issue for f in report["files"] for issue in f["problems"]},
                             {"missing-or-unsafe-path", "source-sha256-mismatch", "declared-dimensions-mismatch"})
            self.assertTrue((root / "report/artwork-audit.json").is_file())


if __name__ == "__main__":
    unittest.main()
