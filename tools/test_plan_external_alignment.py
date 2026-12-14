import json
from pathlib import Path
import tempfile
import unittest
from plan_external_alignment import draft_rows, propose, sha


class AlignmentTests(unittest.TestCase):
    def setUp(self):
        self.book = {'blocks': [{'id':'a','fr':'Un texte.'}, {'id':'b','fr':'Deux mots.'}, {'id':'c','fr':'Déjà traduit.','el':'Ήδη'}]}

    def row(self, n, fr):
        return ('draft.json', (0,n), 'Ελληνικά', None if fr is None else {'source':fr,'sourceUrl':'https://example.org'})

    def test_exact_and_whitespace(self):
        r = propose(self.book,'fr',[self.row(1,'Un  texte.'),self.row(2,'Deux mots.')])
        self.assertEqual([x['canonicalId'] for x in r['proposals']],['a','b'])
        self.assertEqual(r['remainingCanonicalIds'],[])
        self.assertFalse(r['autoApply'])
        self.assertNotIn('el',self.book['blocks'][0])

    def test_no_witness(self):
        self.assertEqual(propose(self.book,'fr',[self.row(1,None)])['unresolved'][0]['reason'],'missing-source-witness')

    def test_changed_source(self):
        self.assertEqual(propose(self.book,'fr',[self.row(1,'Un texte!')])['unresolved'][0]['reason'],'source-differs-or-segmentation')

    def test_ambiguous(self):
        self.book['blocks'].append({'id':'d','fr':'Un texte.'})
        self.assertEqual(propose(self.book,'fr',[self.row(1,'Un texte.')])['unresolved'][0]['reason'],'ambiguous-source')

    def test_existing(self):
        self.assertEqual(propose(self.book,'fr',[self.row(1,'Déjà traduit.')])['unresolved'][0]['reason'],'existing-Greek')

    def test_reverse_order(self):
        r = propose(self.book,'fr',[self.row(1,'Deux mots.'),self.row(2,'Un texte.')])
        self.assertTrue(r['orderConflict'])
        self.assertEqual(r['proposals'],[])

    def test_duplicate_target(self):
        r = propose(self.book,'fr',[self.row(1,'Un texte.'),self.row(2,'Un texte.')])
        self.assertTrue(r['orderConflict'])
        self.assertEqual(r['proposals'],[])

    def test_duplicate_canonical_id(self):
        self.book['blocks'].append({'id':'a','fr':'Other'})
        with self.assertRaises(ValueError):
            propose(self.book,'fr',[])

    def test_draft_hash_and_witness(self):
        with tempfile.TemporaryDirectory() as tmp:
            root=Path(tmp); rel='data/translation-staging/test.json'; p=root/rel
            p.parent.mkdir(parents=True)
            raw=json.dumps({'work':'lupin/sholmes.json','rows':[{'sourceLine':1,'el':'Ελληνικά'}]}).encode()
            p.write_bytes(raw)
            s={'path':rel,'sha256':sha(raw),'witnesses':[{'sectionIndex':0,'sourceLine':1,'source':'Un texte.','sourceUrl':'https://example.org'}]}
            self.assertEqual(len(draft_rows(root,s,'lupin/sholmes.json')),1)
            s['sha256']='bad'
            with self.assertRaises(ValueError):
                draft_rows(root,s,'lupin/sholmes.json')


if __name__ == '__main__':
    unittest.main()
