import unittest
from tools.apply_translation_queue import apply, digest, dump

class Reader:
    def __init__(self, files): self.files = files
    def read(self, name): return self.files[name]

class IncrementalTest(unittest.TestCase):
    def setUp(self):
        self.name = 'lupin/test.json'
        files = {
            self.name: dump({'id':'test','status':'source','blocks':[{'id':'a','fr':'Un'},{'id':'b','fr':'Deux'}]}),
            'lupin/catalogue.json': dump({'works':[{'id':'test','status':'source'}]}),
            'wpf-index.json': dump({'Works':[{'Path':self.name,'OriginalLanguage':'fr','OriginalBlocks':2,'GreekAligned':0,'GreekBlocks':0,'Languages':['fr'],'Status':'source'}]}),
            'wpf-inventory.json': dump({'Counts':{'originalBlocks':2,'alignedGreekBlocks':0,'greekBlocks':0},'BookHashes':{}}),
        }
        self.reader = Reader(files)
        self.pinned = {'corpus':'R1','files':{k:digest(v) for k,v in files.items()}}
    def patch(self, base, rev, bid, src, el, total, next_id):
        return {'baseRevision':base,'revision':rev,'work':self.name,'changes':[{'id':bid,'source_sha256':digest(src.encode()),'el':el}],'progress':{'round':rev,'translatedSourceBlocks':total,'totalSourceBlocks':2,'remainingSourceBlocks':2-total,'nextUntranslatedId':next_id},'editorialNote':'draft'}
    def test_equivalence_and_isolation(self):
        a=self.patch('R1','R2','a','Un','Ένα',1,'b')
        b=self.patch('R2','R3','b','Deux','Δύο',2,None)
        first, rev, _=apply(self.reader,self.pinned,[a],False)
        a['expectedFiles']={k:digest(v) for k,v in first.items()}
        saved=first.copy()
        second, rev2, _=apply(self.reader,self.pinned,[b],False,initial_changed=first,initial_revision=rev)
        b['expectedFiles']={k:digest(v) for k,v in second.items()}
        self.assertEqual(first,saved)
        self.assertEqual((second,rev2,2),apply(self.reader,self.pinned,[a,b]))
        self.assertEqual((second,rev2,1),apply(self.reader,self.pinned,[b],initial_changed=first,initial_revision=rev))
        b['changes'][0]['source_sha256']='bad'
        with self.assertRaises(ValueError):
            apply(self.reader,self.pinned,[b],initial_changed=first,initial_revision=rev)
        self.assertEqual(first,saved)
    def test_incomplete_state_rejected(self):
        with self.assertRaises(ValueError):
            apply(self.reader,self.pinned,[],initial_changed={})
    def test_wrong_parent_rejected(self):
        with self.assertRaises(ValueError):
            apply(self.reader,self.pinned,[self.patch('R9','R10','a','Un','Ένα',1,'b')],False)
