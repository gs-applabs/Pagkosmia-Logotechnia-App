import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch
import subprocess
import json
import hashlib
from tools import recover_corpus_local as recovery

class LocalDownloadTests(unittest.TestCase):
    def setUp(self):
        self.pinned={"corpus":"R260","asset":"PGK-R260-data.zip","release":"data-r260"}
        self.raw=b"fixture archive"
    def test_primary_download(self):
        with tempfile.TemporaryDirectory() as tmp:
            out=Path(tmp)
            def gh(*args,**kwargs):
                Path(args[-1]).write_bytes(self.raw)
            with patch.object(recovery,"gh",side_effect=gh), patch.object(recovery,"validate_download") as validate:
                result=recovery.fetch_base(self.pinned,out,True)
                self.assertEqual(result.name,"PGK-R260-translations.zip")
                self.assertEqual(result.read_bytes(),self.raw)
                self.assertTrue(validate.call_args.args[2])
                self.assertFalse(list(out.glob("*.part")))
    def test_fallback_and_digest(self):
        with tempfile.TemporaryDirectory() as tmp:
            out=Path(tmp)
            def gh(*args,**kwargs):
                if args[0]=="release":
                    Path(args[-1]).write_bytes(b"partial")
                    raise subprocess.CalledProcessError(1,args)
                if kwargs.get("capture"):
                    return json.dumps({"assets":[{"name":self.pinned["asset"],"id":42,"size":len(self.raw),"digest":"sha256:"+hashlib.sha256(self.raw).hexdigest()}]})
                kwargs["stdout"].write(self.raw)
            with patch.object(recovery,"gh",side_effect=gh),patch.object(recovery,"validate_download"):
                self.assertEqual(recovery.fetch_base(self.pinned,out).read_bytes(),self.raw)
                self.assertFalse(list(out.glob("*.part")))
    def test_bad_fallback_removes_partial(self):
        with tempfile.TemporaryDirectory() as tmp:
            out=Path(tmp)
            def gh(*args,**kwargs):
                if args[0]=="release":
                    raise subprocess.CalledProcessError(1,args)
                if kwargs.get("capture"):
                    return json.dumps({"assets":[{"name":self.pinned["asset"],"id":42,"size":999}]})
                kwargs["stdout"].write(self.raw)
            with patch.object(recovery,"gh",side_effect=gh):
                with self.assertRaises(ValueError):
                    recovery.fetch_base(self.pinned,out)
                self.assertEqual(list(out.iterdir()),[])
    def test_reject_text_production_publish(self):
        with patch("sys.argv",["recover","--output","unused","--text-only","--publish"]),patch.object(recovery,"check_checkout") as checkout:
            with self.assertRaises(SystemExit):
                recovery.main()
            checkout.assert_not_called()
    def test_readable_publish_requires_text_mode(self):
        with patch("sys.argv",["recover","--output","unused","--publish-readable"]),patch.object(recovery,"check_checkout") as checkout:
            with self.assertRaises(SystemExit):
                recovery.main()
            checkout.assert_not_called()

if __name__=="__main__":
    unittest.main()
