import hashlib
import json
import tempfile
import unittest
import zipfile
from pathlib import Path
from tools.audit_installed_corpus import audit

class InstalledCorpusAuditTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.source = self.root / 'Corpus'
        self.source.mkdir()
        self.out = self.root / 'recovery'
        self.members = {'wpf-index.json': b'{}', 'license.txt': b'license', 'cover.webp': b'cover'}
        self.manifest = {'corpus':'R260','files':{n:hashlib.sha256(b).hexdigest() for n,b in self.members.items()}}
        for n,b in self.members.items():
            (self.source/n).write_bytes(b)

    def test_all_text_members_are_exact(self):
        (self.source/'cover.webp').unlink()
        report = audit(self.source,self.manifest,self.out)
        self.assertEqual(report['counts'],{'exact':2,'missing':1,'different':0})
        self.assertFalse(report['originalReleaseArchiveVerified'])
        with zipfile.ZipFile(self.out/report['memberVerifiedTextArchive']) as z:
            self.assertEqual(z.read('wpf-index.json'),b'{}')
            self.assertEqual(json.loads(z.read('TRANSLATIONS-MANIFEST.json'))['files']['license.txt'],self.manifest['files']['license.txt'])
        self.assertFalse((self.out/'exact-members'/'cover.webp').exists())

    def test_old_text_never_promoted(self):
        (self.source/'wpf-index.json').write_bytes(b'old')
        report = audit(self.source,self.manifest,self.out)
        self.assertEqual(report['counts']['different'],1)
        self.assertIsNone(report['memberVerifiedTextArchive'])
        self.assertFalse((self.out/'exact-members'/'wpf-index.json').exists())
        self.assertEqual((self.source/'wpf-index.json').read_bytes(),b'old')

    def test_fixture_refused(self):
        (self.source/'CI-FIXTURE.txt').touch()
        with self.assertRaises(ValueError):
            audit(self.source,self.manifest,self.out)

    def test_path_escape_refused(self):
        self.manifest['files']['../outside.json']='0'*64
        with self.assertRaises(ValueError):
            audit(self.source,self.manifest,self.out)

    def test_existing_output_refused(self):
        self.out.mkdir()
        with self.assertRaises(ValueError):
            audit(self.source,self.manifest,self.out)

if __name__ == '__main__':
    unittest.main()
