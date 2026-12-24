import json
from pathlib import Path
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'tools'))
from artwork_inventory import inventory  # noqa: E402


class ArtworkInventoryTests(unittest.TestCase):
    def test_reports_present_missing_and_undeclared(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            (root / 'covers').mkdir()
            (root / 'covers/a.webp').write_bytes(b'x')
            (root / 'b.json').write_text(json.dumps({'blocks': [{'kind': 'art', 'asset': 'gone.png'}]}), encoding='utf-8')
            (root / 'wpf-index.json').write_text(json.dumps({
                'Works': [{'Id': 'b', 'Title': 'B', 'Path': 'b.json', 'Cover': 'covers/a.jpg', 'BackCover': ''}],
                'Artwork': {'covers/a.webp': 'covers/a.jpg'}}), encoding='utf-8')
            row = inventory(root, [])[0]
        self.assertEqual((row['cover'], row['back'], row['figures'], row['figures_missing'], row['synopsis']),
                         ('ok', 'none', 1, 1, False))


if __name__ == '__main__':
    unittest.main()
