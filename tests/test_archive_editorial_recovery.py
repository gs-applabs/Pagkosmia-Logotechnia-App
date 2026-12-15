import json
from pathlib import Path
import subprocess
import tempfile
import unittest
from tools.archive_editorial_recovery import ACTIVE, ARCHIVE, PINS, archive_plan, archive_recovery, blob_sha


class ArchiveRecoveryTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.root = Path(self.tmp.name)
        (self.root / ACTIVE).mkdir(parents=True)
        (self.root / PINS.parent).mkdir(parents=True)
        self.raw = b'{"revision":"R1","changes":[]}\n'
        self.path = ACTIVE / 'R1.json'
        (self.root / self.path).write_bytes(self.raw)
        (self.root / PINS).write_text(json.dumps({'patches': {'R1': blob_sha(self.raw)}}))
        subprocess.run(['git', 'init', '-q', str(self.root)], check=True)
        subprocess.run(['git', 'add', '.'], cwd=self.root, check=True)

    def test_move_preserves_exact_blob_and_pin(self):
        self.assertEqual(archive_recovery(self.root, [self.path]), 1)
        self.assertFalse((self.root / self.path).exists())
        self.assertEqual((self.root / ARCHIVE / 'R1.json').read_bytes(), self.raw)
        self.assertEqual(archive_plan(self.root, []), [])

    def test_stale_pin_rejects_before_mutation(self):
        (self.root / self.path).write_bytes(self.raw + b' ')
        with self.assertRaisesRegex(ValueError, 'stale editorial pin'):
            archive_recovery(self.root, [self.path])
        self.assertTrue((self.root / self.path).exists())
        self.assertFalse((self.root / ARCHIVE).exists())

    def test_duplicate_revision_rejected(self):
        (self.root / ARCHIVE).mkdir()
        (self.root / ARCHIVE / 'R1.json').write_bytes(self.raw)
        with self.assertRaisesRegex(ValueError, 'Duplicate active'):
            archive_plan(self.root, [self.path])

    def test_duplicate_input_rejected(self):
        with self.assertRaisesRegex(ValueError, 'duplicate recovery path'):
            archive_plan(self.root, [self.path, self.path])

    def test_unreviewed_input_preserved(self):
        p = ACTIVE / 'R2.json'
        raw = b'{"revision":"R2","changes":[]}\n'
        (self.root / p).write_bytes(raw)
        subprocess.run(['git', 'add', str(p)], cwd=self.root, check=True)
        self.assertEqual(archive_recovery(self.root, [self.path, p]), 2)
        self.assertEqual((self.root / ARCHIVE / 'R2.json').read_bytes(), raw)


if __name__ == '__main__':
    unittest.main()
