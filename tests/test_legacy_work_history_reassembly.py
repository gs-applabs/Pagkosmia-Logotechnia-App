"""Verify the historical JSON reconstruction against its immutable Git blob."""
import hashlib
import unittest
from tools.reassemble_legacy_work_history import blob_id, recover, PIN

class LegacyHistoryTests(unittest.TestCase):
    def test_git_empty_blob(self):
        self.assertEqual(blob_id(b""), "e69de29bb2d1d6434b8b29ae775ad8c2e48c5391")
    def test_full_original(self):
        raw = recover()
        self.assertEqual(len(raw), 6710760)
        self.assertEqual(hashlib.sha1(b"blob 6710760" + bytes([0]) + raw).hexdigest(), PIN)

if __name__ == "__main__":
    unittest.main()
