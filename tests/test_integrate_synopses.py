import copy
import json
import unittest
from tools.integrate_synopses import dump, sha, project, verify

class SynopsisTests(unittest.TestCase):
    def fixture(self):
        names = ["cases/blue.json", "lupin/barre.json"]
        a = {"blocks":[{"id":"a","fr":"original","el":"μετάφραση"}],"cover":"cover.webp"}
        b = {"blocks":[{"id":"b","fr":"source","el":"κείμενο"}],"intro":["παλαιό Α","παλαιό Β"],"backCover":"back.webp"}
        raw = dict(zip(names, map(dump,[a,b])))
        raw["wpf-index.json"] = dump({"Works":[{"Path":names[0],"Intro":[]},{"Path":names[1],"Intro":[]},{"Path":"","Intro":[]}],"Artwork":{}})
        raw["wpf-inventory.json"] = dump({"Counts":{"entriesWithTwoIntroParagraphs":0},"BookHashes":{n:sha(raw[n]) for n in names}})
        return raw, {n:["νέα παράγραφος Α","νέα παράγραφος Β"] for n in names}
    def test_insert_preserve_and_verify(self):
        raw, s = self.fixture()
        result, report = project(raw,s)
        self.assertEqual((report["inserted"],report["preserved"],verify(result,s,report)),(1,1,2))
        self.assertEqual(json.loads(result["cases/blue.json"])["blocks"],json.loads(raw["cases/blue.json"])["blocks"])
        self.assertEqual(json.loads(result["lupin/barre.json"])["intro"],json.loads(raw["lupin/barre.json"])["intro"])
        self.assertEqual(json.loads(result["lupin/barre.json"])["synopsis"],s["lupin/barre.json"])
        self.assertEqual(json.loads(result["cases/blue.json"])["cover"],"cover.webp")
    def test_reject_missing_scope_and_tampered_book(self):
        raw,s=self.fixture()
        with self.assertRaises(ValueError): project(raw,{"cases/blue.json":s["cases/blue.json"]})
        changed=dict(raw); changed["cases/blue.json"]+=b" "
        with self.assertRaises(ValueError): project(changed,s)
    def test_reject_index_placement_tampering(self):
        raw,s=self.fixture()
        result,report=project(raw,s)
        idx=json.loads(result["wpf-index.json"]); idx["Works"][0]["Intro"]=[]
        result["wpf-index.json"]=dump(idx)
        with self.assertRaises(ValueError): verify(result,s,report)

    def test_exact_synopsis_readback(self):
        raw,s=self.fixture()
        result,report=project(raw,s)
        idx=json.loads(result["wpf-index.json"]); idx["Works"][0]["Synopsis"]=["wrong","text"]
        result["wpf-index.json"]=dump(idx)
        with self.assertRaises(ValueError): verify(result,s,report)
