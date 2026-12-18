import json
import tempfile
import unittest
import zipfile
from pathlib import Path
from tools.scan_text_integrity import analyze, scan

class IntegrityTest(unittest.TestCase):
    def test_detect_and_preserve_authorial_ellipsis(self):
        rows=[{"id":"a","fr":"un texte parfaitement normal…","el":"Κανονικό κείμενο…"},
              {"id":"b","fr":"corrompu \ufffd [illisible]","el":"Î±"},
              {"id":"b","fr":"source","el":"μετάφραση"},
              {"witnessId":"x","el":""}]
        result=analyze(json.dumps({"blocks":rows}).encode(),"x.json","test")
        kinds=[x["kind"] for x in result["flags"]]
        for kind in ("invalid-character","explicit-gap-marker","possible-mojibake","repeated-id-in-array","empty-translation-candidate"):
            self.assertIn(kind,kinds)
        self.assertFalse(any(x["id"]=="a" for x in result["flags"]))
        self.assertEqual(result["fields"],7)

    def test_scope_and_optional_corpus(self):
        with tempfile.TemporaryDirectory() as t:
            repo=Path(t)
            for root in ("data","history"):
                (repo/root).mkdir()
                (repo/root/"a.json").write_text('{"blocks":[{"id":"a","source":"text","el":"κείμενο"}]}',encoding="utf-8")
            z=repo/"corpus.zip"
            with zipfile.ZipFile(z,"w") as archive:
                archive.writestr("book.json",'{"blocks":[{"id":"a","fr":"texte","el":"κείμενο"}]}')
            out=scan(repo,z)
            self.assertEqual(out["counts"]["repository-current"]["fields"],2)
            self.assertEqual(out["counts"]["repository-history"]["fields"],2)
            self.assertEqual(out["counts"]["supplied-corpus"]["fields"],2)
            self.assertFalse(out["editorialCertification"])
            self.assertFalse(out["sourceCollationComplete"])

    def test_bad_json(self):
        self.assertEqual(analyze(b"{","x","test")["flags"][0]["kind"],"invalid-json-or-encoding")

if __name__=="__main__":
    unittest.main()
