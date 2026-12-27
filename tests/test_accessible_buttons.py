"""A button whose content is an icon and a TextBlock has no automation name unless one is set."""
from pathlib import Path
import re
import unittest

XAML = Path(__file__).resolve().parents[1] / 'PGK.Desktop.Wpf' / 'MainWindow.xaml'


class AccessibleButtonTests(unittest.TestCase):
    def test_composite_buttons_are_named(self):
        text = XAML.read_text(encoding='utf-8-sig')
        unnamed = [tag for tag, body in re.findall(r'(<Button\b[^>]*(?<!/)>)(.*?)</Button>', text, re.S)
                   if 'Content="' not in tag and 'AutomationProperties.Name="' not in tag]
        self.assertEqual(unnamed, [])


if __name__ == '__main__':
    unittest.main()
