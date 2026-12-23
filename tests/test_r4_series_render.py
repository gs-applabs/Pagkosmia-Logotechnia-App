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
