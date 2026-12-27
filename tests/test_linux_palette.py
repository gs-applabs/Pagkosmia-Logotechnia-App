"""The Linux front-end carries the Windows theme values; keep the two tables identical."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
ROW = re.compile(r'new\("([^"]+)",((?:"#[0-9A-Fa-f]{6}",?){11})\)')


def table(path):
    return ROW.findall((ROOT / path).read_text(encoding='utf-8'))


class LinuxPaletteTests(unittest.TestCase):
    def test_nine_themes_match_windows(self):
        windows = table('PGK.Desktop.Wpf/Services/ThemePalette.cs')
        linux = table('PGK.Desktop.Linux/Palette.cs')
        self.assertEqual(len(windows), 9)
        self.assertEqual(linux, windows)


if __name__ == '__main__':
    unittest.main()
