import tempfile
import unittest
from pathlib import Path
import hashlib
import zipfile
from tools import publish_verified_legacy_assets as m

class ReviewTests(unittest.TestCase):
    def test_exact_member_rights_required(self):
        with tempfile.TemporaryDirectory() as d:
            p=Path(d)/"a.zip"
            with zipfile.ZipFile(p,"w") as z:
                z.writestr("a.txt","public text")
            row={"id":"1","name":"a.zip","sha256":m.digest(p),"bytes":p.stat().st_size}
            plan=[(row,p)]
            rev=m.draft(plan)
            self.assertFalse(m.approved(row,p,rev))
            rev["approvedBy"]="reviewer"
            rev["assets"]["1"].update(basis="original-authored",evidence="review",privacyReviewed=True,securityReviewed=True)
            self.assertFalse(m.approved(row,p,rev))
            rev["assets"]["1"]["members"]["a.txt"].update(basis="original-authored",evidence="review")
            self.assertTrue(m.approved(row,p,rev))
            rev["assets"]["1"]["members"]["a.txt"]["sha256"]="0"*64
            self.assertFalse(m.approved(row,p,rev))

    def test_unsafe_zip_member_rejected(self):
        with tempfile.TemporaryDirectory() as d:
            p=Path(d)/"a.zip"
            with zipfile.ZipFile(p,"w") as z:
                z.writestr("../outside.txt","bad")
            with self.assertRaises(ValueError):
                m.archive_members(p,"a.zip")

    def test_wrong_hash_rejected(self):
        with tempfile.TemporaryDirectory() as d:
            p=Path(d)/"a.bin"
            p.write_bytes(b"fixture")
            with self.assertRaises(ValueError):
                m.exact(p,{"name":"a.bin","bytes":7,"sha256":"0"*64})

if __name__=="__main__":
    unittest.main()
