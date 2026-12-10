import io
import json
import unittest
from tools.apply_translation_queue import dump, digest
from tools.materialize_text_corpus import verify_books, make_packets
from tools.consolidate_recovery import verify_base_archive


class MaterializationTests(unittest.TestCase):
    def fixture(self):
        path = 'lupin/test.json'
        book = {'id':'test','blocks':[{'id':'p1','fr':'Bonjour','el':'Καλημέρα'},
                                      {'id':'p2','fr':'Bonsoir'}]}
        raw = dump(book)
        index = {'Works':[{'Path':path,'OriginalLanguage':'fr','OriginalBlocks':2,'GreekAligned':1,'GreekBlocks':1}]}
        inv = {'BookHashes':{path:digest(raw)},'Counts':{'originalBlocks':2,'alignedGreekBlocks':1}}
        return {path:raw,'wpf-index.json':dump(index),'wpf-inventory.json':dump(inv)}

    def test_exact_compressed_archive_admission(self):
        full, text = b"full archive bytes", b"text archive bytes"
        pinned = {"corpus": "R260", "bytes": len(full), "sha256": digest(full)}
        lock = {"corpus": "R260", "bytes": len(text), "sha256": digest(text)}
        self.assertEqual(verify_base_archive(io.BytesIO(full), pinned, lock), (digest(full), "full"))
        stream = io.BytesIO(text)
        self.assertEqual(verify_base_archive(stream, pinned, lock), (digest(text), "translations"))
        self.assertEqual(stream.tell(), 0)
        for tampered in (b"X" + text[1:], text + b"\x00"):
            with self.assertRaises(ValueError):
                verify_base_archive(io.BytesIO(tampered), pinned, lock)
        with self.assertRaises(ValueError):
            verify_base_archive(io.BytesIO(text), pinned, {**lock, "corpus": "R259"})

    def test_actual_book_counts(self):
        self.assertEqual(verify_books(self.fixture()),{'originalBlocks':2,'alignedGreekBlocks':1,'books':1})

    def test_tampered_book(self):
        files = self.fixture()
        files['lupin/test.json'] += b' '
        with self.assertRaises(ValueError): verify_books(files)

    def test_false_count_rejected(self):
        files = self.fixture()
        idx = json.loads(files['wpf-index.json'])
        idx['Works'][0]['GreekAligned'] = 2
        files['wpf-index.json'] = dump(idx)
        with self.assertRaises(ValueError): verify_books(files)

    def test_duplicate_path_rejected(self):
        files = self.fixture()
        idx = json.loads(files['wpf-index.json'])
        idx['Works'].append(idx['Works'][0])
        files['wpf-index.json'] = dump(idx)
        with self.assertRaises(ValueError): verify_books(files)

    def test_packet_reconstruction(self):
        files = self.fixture()
        packets = make_packets(files, 'R376', limit=10)
        index = json.loads(packets['index.json'])
        self.assertEqual(index['revision'],'R376')
        work = index['works'][0]
        self.assertEqual(len(work['packets']),2)
        rebuilt = [row for p in work['packets'] for row in json.loads(packets[p['path']])['blocks']]
        self.assertEqual(rebuilt,json.loads(files['lupin/test.json'])['blocks'])


if __name__ == '__main__':
    unittest.main()
