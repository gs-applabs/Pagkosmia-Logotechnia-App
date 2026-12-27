import hashlib
import importlib.util
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

spec = importlib.util.spec_from_file_location("r7", Path(__file__).resolve().parents[1] / "tools/intro/stage_r7_review.py")
r7 = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r7)


class R7ReviewTests(unittest.TestCase):
    def test_exact_pins(self):
        data = b"media"
        digest = hashlib.sha256(data).hexdigest()
        r7.verify(data, len(data), digest)
        for invalid in (b"other", b"media!"):
            with self.assertRaises(ValueError):
                r7.verify(invalid, len(data), digest)

    def test_stage_rejects_wrong_commit_and_existing_output(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            (root / "out").mkdir()
            with self.assertRaises(ValueError):
                r7.stage(root, root / "player", root / "out")
            with patch.object(r7.subprocess, "check_output", return_value="wrong\n"):
                with self.assertRaisesRegex(ValueError, "Wrong central"):
                    r7.stage(root, root / "player", root / "new")
            self.assertFalse((root / "new").exists())

    def test_stage_preserves_approved_page(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            player = root / "player"
            player.mkdir()
            html = b'<video src="intro.webm"></video>'
            (player / "index.html").write_bytes(html)
            (player / "intro.css").write_bytes(b"css")
            (player / "intro.js").write_bytes(b"js")
            data = b"test media"
            digest = hashlib.sha256(data).hexdigest()
            with patch.object(r7, "PINS", {"x": ("intro.mp4", len(data), digest), "y": ("poster-clean.png", len(data), digest)}), \
                 patch.object(r7.subprocess, "check_output", side_effect=[r7.CENTRAL_COMMIT+"\n", data, data]):
                r7.stage(root, player, root / "review")
            self.assertEqual((player / "index.html").read_bytes(), html)
            self.assertEqual((root / "review/index.html").read_bytes(), html.replace(b"webm", b"mp4"))
            self.assertEqual((root / "review/intro.mp4").read_bytes(), data)
            self.assertTrue((root / "review/review-receipt.json").exists())
