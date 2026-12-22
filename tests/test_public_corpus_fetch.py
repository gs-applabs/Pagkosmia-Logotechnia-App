import hashlib
import io
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch
from tools import fetch_public_corpus as m

class PublicCorpusTests(unittest.TestCase):
    def test_exact_public_download(self):
        raw=b"fixture"
        row=("tag","a.zip",len(raw),hashlib.sha256(raw).hexdigest())
        with tempfile.TemporaryDirectory() as d,patch.dict(m.ASSETS,{"fixture":row}),patch.object(m.urllib.request,"urlopen",return_value=io.BytesIO(raw)) as get:
            p=m.fetch("fixture",Path(d))
            self.assertEqual(p.read_bytes(),raw)
            self.assertTrue(get.call_args.args[0].full_url.startswith("https://github.com/"+m.REPO+"/"))
            self.assertNotIn("Authorization",get.call_args.args[0].headers)

    def test_hash_failure_leaves_no_asset(self):
        with tempfile.TemporaryDirectory() as d,patch.dict(m.ASSETS,{"fixture":("tag","a.zip",1,"0"*64)}),patch.object(m.urllib.request,"urlopen",return_value=io.BytesIO(b"x")):
            with self.assertRaises(ValueError):
                m.fetch("fixture",Path(d))
            self.assertEqual(list(Path(d).iterdir()),[])

    def test_refuses_overwrite(self):
        with tempfile.TemporaryDirectory() as d,patch.dict(m.ASSETS,{"fixture":("tag","a.zip",1,"0"*64)}),patch.object(m.urllib.request,"urlopen") as get:
            p=Path(d)/"a.zip"
            p.write_bytes(b"old")
            with self.assertRaises(FileExistsError):
                m.fetch("fixture",Path(d))
            self.assertEqual(p.read_bytes(),b"old")
            get.assert_not_called()

if __name__=="__main__":
    unittest.main()
