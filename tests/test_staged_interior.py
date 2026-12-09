import json
from pathlib import Path
import tempfile
import unittest
from tools.integrate_staged_interior import sha, verify_inserted, verify_transfer, safe


def write(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, ensure_ascii=False), encoding='utf-8')


class StagedInteriorTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.root = Path(self.tmp.name)
        self.bundle = self.root / 'bundle'
        self.corpus = self.root / 'corpus'
        self.bundle.mkdir()
        self.corpus.mkdir()
        self.work = 'lupin/test.json'
        self.asset = 'figures/v08/test.webp'
        self.anchor = {'id':'p1','kind':'paragraph','el':'Κείμενο'}
        self.anchor_hash = sha(self.anchor['el'].encode('utf-8'))
        self.raw = b'test image bytes'
        self.block = {'id':'art1','kind':'art','asset':'v08/test.webp','illustrationStatus':'provisional-editorial-review',
                      'assetSha256':sha(self.raw),'sceneEvidence':{'anchorBlockIds':['p1'],'anchorGreekSha256':self.anchor_hash}}
        self.job = {'work':self.work,'block_id':'art1','anchor':'p1','sha256':sha(self.raw),'integration_eligible_provisional':True}
        self.report = {'insertedInStaging':1,'images':[{'work':self.work,'id':'art1','status':'INSERTED_IN_STAGING',
                        'anchor':'p1','anchorGreekSha256':self.anchor_hash,'asset':self.asset}]}
        write(self.bundle/'manifest.json',{'jobs':[self.job]})
        write(self.corpus/self.work,{'blocks':[self.anchor,self.block]})
        write(self.corpus/'wpf-index.json',{'Artwork':{self.asset:self.asset}})
        p=self.corpus/self.asset
        p.parent.mkdir(parents=True)
        p.write_bytes(self.raw)

    def verify(self):
        return verify_inserted(self.corpus,self.report,self.bundle)

    def test_inserted(self):
        self.assertEqual(self.verify(),1)

    def test_changed_anchor(self):
        self.anchor['el']='Άλλο κείμενο'
        write(self.corpus/self.work,{'blocks':[self.anchor,self.block]})
        with self.assertRaises(ValueError): self.verify()

    def test_both_asset_and_book_hash_changed(self):
        raw=b'wrong image'
        (self.corpus/self.asset).write_bytes(raw)
        self.block['assetSha256']=sha(raw)
        write(self.corpus/self.work,{'blocks':[self.anchor,self.block]})
        with self.assertRaises(ValueError): self.verify()

    def test_held_job_cannot_be_inserted(self):
        self.job['integration_eligible_provisional']=False
        write(self.bundle/'manifest.json',{'jobs':[self.job]})
        with self.assertRaises(ValueError): self.verify()

    def test_missing_result_rejected(self):
        self.report={'insertedInStaging':0,'images':[]}
        with self.assertRaises(ValueError): self.verify()

    def test_path_traversal(self):
        for path in ('../outside','/absolute','C:drive','figures\\outside'):
            with self.subTest(path=path), self.assertRaises(ValueError): safe(self.corpus,path)

    def test_transfer(self):
        assets=[]; jobs=[]
        for i in range(25):
            name=f'{i}.webp'; raw=str(i).encode()
            (self.bundle/name).write_bytes(raw)
            assets.append({'name':name,'work':self.work,'sha256':sha(raw),'bytes':len(raw),'eligible':i<11})
            jobs.append({'source_png':name,'work':self.work,'sha256':sha(raw),'integration_eligible_provisional':i<11})
        write(self.bundle/'transfer-verified.json',{'assets':assets})
        write(self.bundle/'manifest.json',{'jobs':jobs})
        self.assertEqual(len(verify_transfer(self.bundle)),25)
        (self.bundle/'0.webp').write_bytes(b'tampered')
        with self.assertRaises(ValueError): verify_transfer(self.bundle)


if __name__ == '__main__':
    unittest.main()
