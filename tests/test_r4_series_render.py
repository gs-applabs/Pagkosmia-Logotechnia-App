import json,unittest,hashlib
from pathlib import Path
from PIL import Image
from tools import render_r4_series as r

ROOT=Path(__file__).resolve().parents[1]
DATA=ROOT/"data/visual-staging/r4-series"
class R4RenderTests(unittest.TestCase):
    def test_exact_owner_front(self):
        raw,im=r.approved_template(DATA/"approved-fantine-front.png")
        self.assertEqual(im.size,(1748,2480))
        self.assertEqual(r.sha(raw),r.FRONT_SHA)
    def test_scope_and_exact_source_pins(self):
        plan=json.loads((DATA/"plan.json").read_bytes())
        review=json.loads((DATA/"hugo-verne-crops.json").read_bytes())
        pins=json.loads((ROOT/"data/consolidated-manifest.json").read_bytes())["files"]
        self.assertEqual(len(review["works"]),22)
        self.assertEqual(len([w for w in plan["works"] if w["work"].startswith(("hugo/","verne/"))]),23)
        for key,x in review["works"].items():
            a=x["illustration"]
            self.assertEqual(a["sha256"],pins[a["file"].removeprefix("originals/")])
            self.assertEqual(len(a["crop"]),4)
        self.assertEqual(review["authors"],{})
    def test_greek_uppercase(self):
        self.assertEqual(r.upper_title("Οι Άθλιοι — Φαντίνα"),"ΟΙ ΑΘΛΙΟΙ — ΦΑΝΤΙΝΑ")

    def test_fantine_title_hierarchy_metadata(self):
        plan=json.loads((DATA/"plan.json").read_bytes())
        rows=[w for w in plan["works"] if w["work"].startswith("hugo/miserables-")]
        self.assertEqual(len(rows),5)
        self.assertEqual(len({w["frontLayout"]["editionLine"] for w in rows}),5)
        for w in rows:
            self.assertEqual(w["frontLayout"]["mainTitle"]+" — "+w["frontLayout"]["subtitle"],w["title"])
            self.assertTrue(w["frontLayout"]["editionLine"].endswith("1862"))
    def test_cosette_review_assets(self):
        review=json.loads((DATA/"cosette-style-review.json").read_bytes())
        f=review["candidateFront"];raw=(DATA/f["file"]).read_bytes()
        self.assertEqual(r.sha(raw),f["sha256"])
        with Image.open(DATA/f["file"]) as im:
            self.assertEqual(im.size,(1748,2480));self.assertEqual(im.n_frames,1)
            self.assertGreater(im.info["dpi"][0],299)
        item=review["works"]["hugo/miserables-2.json"]
        _,art=r.checked(DATA,item["illustration"])
        self.assertTrue(1.6<=art.width/art.height<=2.1)
        self.assertFalse(review["styleAccepted"])
