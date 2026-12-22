"""Static regression checks for book-layout requirements. Runtime tests run on Windows."""
from pathlib import Path

base = Path(__file__).resolve().parents[1]
src = base / 'PGK.Desktop.Wpf' / 'Services'
layout = (src / 'A5BookLayout.cs').read_text(encoding='utf-8-sig')
export = (src / 'EditionExport.cs').read_text(encoding='utf-8-sig')
html = (src / 'ExportDraft.cs').read_text(encoding='utf-8-sig')
assert 'new(148*Mm,210*Mm)' in layout, 'ISO A5 page'
typography = (src / 'ReaderTypography.cs').read_text(encoding='utf-8-sig')
assert 'Default {get;}=new("Georgia",10.6*96/72,0,false)' in typography, 'Default book typography'
for fragment in ('FontFamily=new FontFamily(edition.Typography.Font)', 'FontSize=edition.Typography.Dip', 'LineHeight=edition.Typography.LineHeightDip', 'TextAlignment=edition.Typography.Alignment', 'IsHyphenationEnabled=edition.Typography.Hyphenation'):
    assert fragment in layout, 'PDF typography: '+fragment
for fragment in ('ed.Typography.Css', 'ed.Typography.Font', 'ed.Typography.HalfPoints', 'ed.Typography.WordAlignment', 'ed.Typography.Hyphenation', 'ed.Typography.WordLineSpacing', 'autoHyphenation'):
    assert fragment in export, 'EPUB/DOCX typography: '+fragment
assert 'ed.Typography.Css' in html and 'LineHeightDip' in typography, 'Shared HTML and physical typography'
assert '19*Mm,19*Mm,14*Mm' in layout, 'Mirrored 19/14 mm margins'
assert 'συνέχεια' not in layout, 'Chapter headings are never repeated'
assert 'Links(int index)' in layout and 'd.Page+1' in layout, 'Clickable contents with physical page numbers'
assert 'work.BackCover' in layout and 'Εκκρεμεί εγκεκριμένο οπισθόφυλλο' in layout, 'Real back cover or declared gap'
assert 'NonSpacingMark' in export, 'Accentless uppercase titles'
for fragment in ('PAGEREF', 'header1.xml', 'footer1.xml', 'word/styles.xml', 'mirrorMargins', 'evenPage', 'oddPage'):
    assert fragment in export, fragment
assert 'File.Move(tmp,dest,true)' in export and 'File.Move(temp,dest,true)' in html, 'Replace only after a successful export'
for fragment in ('size:148mm 210mm', '@top-center', '@bottom-center'):
    assert fragment in html, fragment
preview = (base / 'PGK.Desktop.Wpf/Views/A5Preview.cs').read_text(encoding='utf-8-sig')
for fragment in ('SpreadFor', 'index%2==1?index:index-1', 'Visibility.Hidden', 'layout.Links(index)', 'PrintPages(layout,from,to-from+1)', 'chapters.IsKeyboardFocusWithin', 'chapters.SelectedIndex=-1', 'A5 repeated chapter navigation'):
    assert fragment in preview, 'Physical spread preview: '+fragment
assert (base / 'docs/PGK-BOOK-EDITORIAL-CONTRACT-EL.md').exists(), 'Editorial contract document'
print('PASS: A5 typography, clickable contents, centred page furniture, back cover and atomic exports (static)')
