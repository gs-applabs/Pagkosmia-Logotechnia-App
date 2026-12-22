import hashlib
import tempfile
import unittest
import zipfile
from pathlib import Path
from unittest.mock import patch
from tools import recover_corpus_local as recovery

class LocalArchiveTests(unittest.TestCase):
    def test_requires_explicit_base(self):
        with patch("sys.argv",["recover","--output","unused"]):
            with self.assertRaises(SystemExit):
                recovery.main()

    def test_old_publication_modes_rejected(self):
        for flag in ("--publish","--publish-readable"):
            with self.subTest(flag=flag), patch("sys.argv",["recover","--base","x","--output","unused",flag]):
                with self.assertRaises(SystemExit):
                    recovery.main()

    def test_matching_local_text_lock(self):
        with tempfile.TemporaryDirectory() as tmp:
            p=Path(tmp)/"text.zip"
            with zipfile.ZipFile(p,"w") as z:
                z.writestr("TRANSLATIONS-MANIFEST.json","{}")
            pinned={"corpus":"R260"}
            lock={"corpus":"R260","bytes":p.stat().st_size,"sha256":hashlib.sha256(p.read_bytes()).hexdigest()}
            with patch.object(recovery,"verify_text_input") as verify:
                recovery.validate_local_base(p,pinned,True,lock)
                verify.assert_called_once()

    def test_wrong_digest_rejected_before_unpack(self):
        with tempfile.TemporaryDirectory() as tmp:
            p=Path(tmp)/"wrong.zip"
            p.write_bytes(b"fixture")
            pinned={"corpus":"R260","bytes":len(b"fixture"),"sha256":"0"*64}
            with patch.object(recovery,"verify_text_input") as verify:
                with self.assertRaises(ValueError):
                    recovery.validate_local_base(p,pinned,False)
                verify.assert_not_called()

    def test_missing_base_rejected(self):
        with tempfile.TemporaryDirectory() as tmp:
            with self.assertRaises(ValueError):
                recovery.validate_local_base(Path(tmp)/"missing.zip",{"corpus":"R260"},False)

if __name__=="__main__":
    unittest.main()
