import unittest
from tools.corpus_coverage import count_blocks, require_target


class CorpusCoverageTests(unittest.TestCase):
    def test_foreign_source(self):
        rows = [{'fr':'Un', 'el':'Ένα'}, {'fr':'Deux'}, {'el':'Σημείωση'}]
        self.assertEqual(count_blocks(rows, 'fr'), (2, 1, 2))

    def test_greek_originals(self):
        self.assertEqual(count_blocks([{'el':'Κείμενο'}, {'el':' '}], 'el'), (1, 1, 1))

    def test_missing_original(self):
        self.assertEqual(count_blocks([{'el':'Κείμενο'}], ''), (0, 0, 1))

    def test_non_text_values_not_counted(self):
        rows = [{'fr':None, 'el':'Ελληνικά'}, {'fr':123, 'el':'Κείμενο'}, {'fr':'Oui', 'el':None}, {'fr':' ', 'el':[]}, {'fr':'Non', 'el':' '}]
        self.assertEqual(count_blocks(rows, 'fr'), (2, 0, 2))

    def test_target(self):
        target = {'originalBlocks':128919, 'minimumAlignedGreekBlocks':128919}
        require_target(128919, 128919, target)
        for original, aligned in [(128943,128919), (128919,128918), (128919,128920)]:
            with self.subTest(original=original, aligned=aligned):
                with self.assertRaises(ValueError):
                    require_target(original, aligned, target)

    def test_invalid_target(self):
        with self.assertRaises(ValueError):
            require_target(2, 2, {'originalBlocks':2,'minimumAlignedGreekBlocks':3})


if __name__ == '__main__':
    unittest.main()
