import io, json, tempfile, unittest, zipfile
from pathlib import Path
from PIL import Image
from tools import r4_series_sources as r

class R4SourceTests(unittest.TestCase):
    def test_current_plan_covers_all_unique_works(self):
        plan=json.loads(r.PLAN.read_bytes())
        self.assertEqual(len(plan["works"]),117)
        self.assertEqual(len({x["work"] for x in plan["works"]}),117)
        self.assertEqual(sum(a["workCount"] for a in plan["authors"].values()),117)
        self.assertTrue(all(len(x["synopsis"])==2 and all(x["synopsis"]) for x in plan["works"]))
        self.assertTrue(plan["design"]["staticOnly"])
        self.assertIn("no author portrait",plan["design"]["front"])
        self.assertTrue(all(a["portrait"] is None for a in plan["authors"].values()))
    def test_static_decode_and_animated_rejection(self):
        b=io.BytesIO()
        Image.new("RGB",(50,60),"red").save(b,format="PNG")
        self.assertEqual(r.decode(b.getvalue()).size,(50,60))
        b=io.BytesIO()
        Image.new("RGB",(50,60),"red").save(b,format="GIF",save_all=True,append_images=[Image.new("RGB",(50,60),"blue")],duration=100)
        with self.assertRaises(ValueError):r.decode(b.getvalue())
    def test_exact_member_and_rejection(self):
        b=io.BytesIO()
        with zipfile.ZipFile(b,"w") as z:z.writestr("covers/book.jpg",b"old")
        with zipfile.ZipFile(b) as z:
            self.assertEqual(r.read_pinned(z,{"covers/book.jpg":r.sha(b"old")},"covers/book.jpg"),b"old")
            with self.assertRaises(ValueError):r.read_pinned(z,{"covers/book.jpg":r.sha(b"changed")},"covers/book.jpg")
            with self.assertRaises(ValueError):r.read_pinned(z,{},"../evil.jpg")
