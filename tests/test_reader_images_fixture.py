"""Verify the synthetic build never consumes the production visual registry."""
from pathlib import Path
import hashlib
import json
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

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


if __name__ == "__main__":
    unittest.main()
