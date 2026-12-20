import json
import pathlib
import subprocess
import tempfile
import unittest
from unittest.mock import patch
import pgk_sync as sync

class AutoSyncV2Tests(unittest.TestCase):
    def test_windows_child_no_console(self):
        with patch.object(sync.os,'name','nt'), patch.object(sync.subprocess,'CREATE_NO_WINDOW',0x08000000,create=True), patch.object(sync.subprocess,'run',return_value=subprocess.CompletedProcess([],0,b'{"ok":true}',b'')) as child:
            self.assertEqual(sync.GitHub('gh.exe').api('test'),{'ok':True})
            self.assertEqual(child.call_args.kwargs['creationflags'],0x08000000)
            self.assertEqual(child.call_args.kwargs['stdin'],subprocess.DEVNULL)
            self.assertTrue(child.call_args.kwargs['capture_output'])
    def test_posix_no_windows_flags(self):
        with patch.object(sync.subprocess,'run',return_value=subprocess.CompletedProcess([],0,b'{}',b'')) as child:
            sync.GitHub('gh').api('test')
            self.assertEqual(child.call_args.kwargs['creationflags'],0 if sync.os.name!='nt' else subprocess.CREATE_NO_WINDOW)
    def test_lock_excludes_second_run_and_releases(self):
        with tempfile.TemporaryDirectory() as d:
            p=pathlib.Path(d)
            with sync.exclusive_run(p) as first:
                self.assertTrue(first)
                with sync.exclusive_run(p) as second:
                    self.assertFalse(second)
            with sync.exclusive_run(p) as third:
                self.assertTrue(third)
    def test_headless_logging(self):
        with tempfile.TemporaryDirectory() as d:
            args=['pgk_sync.py','--seed',str(pathlib.Path(d)/'seed.zip'),'--state',d]
            with patch.object(sync.sys,'argv',args), patch.object(sync.sys,'stdout',None), patch.object(sync,'run',return_value={'status':'up-to-date'}):
                self.assertEqual(sync.main(),0)
            self.assertEqual(json.loads((pathlib.Path(d)/'last-run.json').read_text())['status'],'up-to-date')
    def test_rollback_rejects_modified_history(self):
        old={'id':'A','path':'data/corpus-sync/patches/A.json','blob':'a'*40,'rows':1}
        new={**old,'blob':'b'*40}
        reg={'schemaVersion':1,'base':{'name':sync.BASE_NAME,'sha256':sync.BASE_SHA},'channel':'review-candidate','packages':[new]}
        with tempfile.TemporaryDirectory() as d:
            p=pathlib.Path(d); sync.atomic_json(p/'current.json',{'packages':[old],'archive':'none','archiveSha256':'none'})
            class GH:
                def head(self): return 'c'*40
                def fetch(self,*args): return sync.dump(reg)
            with self.assertRaisesRegex(ValueError,'Registry history changed'):
                sync.run(p/'seed.zip',p,GH())
    def test_pinned_s193_repair_forces_replay(self):
        old={'id':'S193-fantine-book-07-chapter-09','path':'data/corpus-sync/patches/S193-fantine-book-07-chapter-09.json','blob':'e627af5d45131ed351e2e08bcc3a16a7751b86ec','rows':32}
        new={'id':'S193R-fantine-book-07-chapter-09','path':'data/corpus-sync/patches/S193R-fantine-book-07-chapter-09.json','blob':'8d76ee02e279e6124b7b1e98f824d3e7127bef23','rows':32}
        reg={'schemaVersion':1,'base':{'name':sync.BASE_NAME,'sha256':sync.BASE_SHA},'channel':'review-candidate','packages':[new]}
        with tempfile.TemporaryDirectory() as d:
            p=pathlib.Path(d); sync.atomic_json(p/'current.json',{'packages':[old],'archive':'none','archiveSha256':'none'})
            class GH:
                def head(self): return 'c'*40
                def fetch(self,*args): return sync.dump(reg)
            # Reaching verified seed read means the exact migration passed the prefix gate.
            with patch.object(sync,'read_archive',side_effect=RuntimeError('seed replay reached')):
                with self.assertRaisesRegex(RuntimeError,'seed replay reached'):
                    sync.run(p/'seed.zip',p,GH())

if __name__=='__main__': unittest.main()
