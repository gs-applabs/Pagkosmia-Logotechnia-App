import io, unittest, zipfile, stat, tempfile, pathlib, subprocess, sys, json, hashlib
from apply_upgrade import checked_members, validate_overlay

def archive(names):
    buffer=io.BytesIO()
    with zipfile.ZipFile(buffer,'w') as z:
        for n in names:z.writestr(n,b'x')
    return zipfile.ZipFile(buffer)
class UpgradeTests(unittest.TestCase):
    def test_safe(self):
        with archive(['Source/site/a.json','Source/site/b.json','Wpf/a.cs']) as z:self.assertEqual(len(list(checked_members(z))),3)
    def test_bad_names(self):
        for name in ['../a','/a','a/../b','a//b','a/./b','a\\b','C:/a','a:stream','a/NUL.txt','a/COM1','a/LPT²','a.','a ','a?b','a\x01b']:
            with self.subTest(name=name),archive([name]) as z,self.assertRaises(ValueError):list(checked_members(z))
    def test_collisions(self):
        for names in [['A/x','a/y'],['a','a/b'],['a/','a'],['é/x','e\u0301/y'],['x','x']]:
            with self.subTest(names=names),archive(names) as z,self.assertRaises(ValueError):list(checked_members(z))
    def test_overlay(self):
        with archive(['Source/a']) as a,archive(['source/b']) as b,self.assertRaises(ValueError):validate_overlay(list(checked_members(a)),list(checked_members(b)))
        with archive(['Source/a']) as a,archive(['Source/a']) as b:validate_overlay(list(checked_members(a)),list(checked_members(b)))
    def test_symlink(self):
        mem=io.BytesIO()
        with zipfile.ZipFile(mem,'w') as z:
            i=zipfile.ZipInfo('link');i.create_system=3;i.external_attr=(stat.S_IFLNK|0o777)<<16;z.writestr(i,'target')
        with zipfile.ZipFile(mem) as z,self.assertRaises(ValueError):list(checked_members(z))
    def test_transaction_and_hash(self):
        with tempfile.TemporaryDirectory() as d:
            p=pathlib.Path(d);base=p/'b.zip';up=p/'u.zip';dest=p/'out'
            with zipfile.ZipFile(base,'w') as z:z.writestr('a','old');z.writestr('b','keep')
            def make(content,digest):
                with zipfile.ZipFile(up,'w') as z:
                    z.writestr('a',content);z.writestr('WPF-UPGRADE-MANIFEST.json',json.dumps({'baseSha256':hashlib.sha256(base.read_bytes()).hexdigest(),'files':{'a':digest}}))
            def run():return subprocess.run([sys.executable,str(pathlib.Path(__file__).with_name('apply_upgrade.py')),str(base),str(up),str(dest)],capture_output=True)
            digest=hashlib.sha256(b'new').hexdigest();make('bad',digest);self.assertNotEqual(run().returncode,0);self.assertFalse(dest.exists());make('new',digest);self.assertEqual(run().returncode,0);self.assertEqual((dest/'a').read_text(),'new');self.assertEqual((dest/'b').read_text(),'keep');self.assertNotEqual(run().returncode,0);self.assertEqual((dest/'a').read_text(),'new')
if __name__=='__main__':unittest.main()
