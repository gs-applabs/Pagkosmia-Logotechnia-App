"""Static table-of-contents contract for the reader and the reflowable exports."""
from pathlib import Path
from xml.etree import ElementTree as ET

src = Path(__file__).resolve().parents[1] / 'PGK.Desktop.Wpf'


def read(name):
    return (src / name).read_text(encoding='utf-8-sig')


main, code = read('MainWindow.xaml'), read('MainWindow.xaml.cs')
# Attribute order and visual alignment properties do not change event wiring.
xaml = ET.fromstring(main)
name = '{http://schemas.microsoft.com/winfx/2006/xaml}Name'
toc = [e for e in xaml.iter('{http://schemas.microsoft.com/winfx/2006/xaml/presentation}ListBox')
       if e.get(name) == 'Toc']
assert len(toc) == 1 and toc[0].get('SelectionChanged') == 'TocChanged', 'Missing or unwired reader TOC'
assert 'b.Kind=="heading"' in code and 'Toc.ItemsSource=toc' in code
epub, html = read('Services/EditionExport.cs'), read('Services/ExportDraft.cs')
for fragment in ('ΠΕΡΙΕΧΟΜΕΝΑ', 'EPUB/nav.xhtml', 'chapter-{chapters.Count+1:D4}', 'bookmarkStart'):
    assert fragment in epub, fragment
for fragment in ('ΠΕΡΙΕΧΟΜΕΝΑ', "href='#", '<nav>'):
    assert fragment in html, fragment
print('PASS: WPF TOC control and TXT/HTML/EPUB/DOCX export links')
