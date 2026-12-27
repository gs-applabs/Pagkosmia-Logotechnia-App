"""Fail fast on regressions of covers, theme resources, export menu and event wiring (static)."""
from pathlib import Path
import hashlib, json, re, struct, xml.etree.ElementTree as ET

base = Path(__file__).resolve().parents[1] / 'PGK.Desktop.Wpf'


def read(name):
    return (base / name).read_text(encoding='utf-8-sig')


main, code, app = read('MainWindow.xaml'), read('MainWindow.xaml.cs'), read('App.xaml')
for xaml in base.rglob('*.xaml'):
    if not {'obj', 'bin'} & set(xaml.parts):
        ET.parse(xaml)
layout = read('Services/A5BookLayout.cs')
assert 'UniformToFill' not in main + code + layout, 'Cover image must never crop'
assert 'Stretch=Stretch.Uniform' in code and 'Math.Min(A5.Width/image.PixelWidth' in layout, 'Missing full-cover layout'
assert 'ExportMenuButton' in main and 'BuildExportMenu' in code, 'Export must be one unified menu'
for ext in ('pdf', 'epub', 'docx', 'html', 'txt'):
    assert f'("{ext}",' in code, ext
modes = re.search(r'Modes=\[(.*?)\];', read('Services/EditionExport.cs')).group(1)
assert len(modes.split(',')) == 5, 'Five export editions required'
for fragment in ('Resources/Controls.xaml', 'x:Key="Shell"', 'x:Key="Paper"', 'x:Key="Ink"', 'x:Key="Accent"'):
    assert fragment in app, fragment
# Shared resources must now be resolved from the actual pinned WPF assembly.
ns = {'w': 'http://schemas.microsoft.com/winfx/2006/xaml/presentation'}
sources = [d.get('Source') for d in ET.fromstring(app).findall('.//w:ResourceDictionary', ns)]
for uri in ('/Opsis.UI.Wpf;component/Themes/opsis-ui6-light.xaml',
            '/Opsis.UI.Wpf;component/Themes/Controls.xaml'):
    assert sources.count(uri) == 1, uri
assert not any(uri and uri.startswith('Resources/Opsis/') for uri in sources), 'Legacy local theme loaded'
manifest = json.loads(read('libs/Opsis.UI.Wpf.manifest.json'))
assert manifest['assemblyName'] == 'Opsis.UI.Wpf'
assert manifest['targetFramework'] == 'net11.0-windows'
assert manifest['assemblyVersion'] == '0.6.1.0'
digest = hashlib.sha256((base / 'libs/Opsis.UI.Wpf.dll').read_bytes()).hexdigest()
assert digest == manifest['sha256'].lower(), 'Shared WPF binary hash mismatch'
assert digest.upper() in read('PGK.Desktop.Wpf.csproj'), 'Build must enforce the same pinned binary'
# Runtime UI smoke below the build pipeline must still resolve OpsisCardStyle.
assert 'StaticResource OpsisCardStyle' in main, 'Shared Opsis cards'
palette = read('Services/ThemePalette.cs')
def luminance(value):
    channels = [int(value[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return sum(w * (c / 12.92 if c <= .03928 else ((c + .055) / 1.055) ** 2.4) for w, c in zip((.2126, .7152, .0722), channels))
def contrast(a, b):
    high, low = sorted((luminance(a), luminance(b)), reverse=True)
    return (high + .05) / (low + .05)
themes = re.findall(r'new\("([^"]+)",((?:"#[0-9A-F]{6}",?)+)\)', palette)
assert len(themes) >= 3, 'Themes'
for name, values in themes:
    shell, panel, paper, ink, muted, stroke, accent, accent_ink, header, header_ink, header_muted = re.findall('#[0-9A-F]{6}', values)
    for fg, bg in ((ink, shell), (ink, panel), (ink, paper), (muted, panel), (muted, paper), (accent_ink, accent), (header_ink, header), (header_muted, header)):
        assert contrast(fg, bg) >= 4.5, (name, fg, bg, round(contrast(fg, bg), 2))
for marker in ('LibraryPanel', 'Toc', 'ReaderScroll', 'Tabs', 'LanguageFilter', 'OnlyFavorites', 'ListMode'):
    assert f'x:Name="{marker}"' in main, marker
events = r'(?:Click|KeyDown|Closing|SelectionChanged|TextChanged|Checked|Unchecked|MouseDoubleClick|ScrollChanged)="(\w+)"'
for event in re.findall(events, main):
    assert re.search(r'\b' + event + r'\s*\(', code), event
icon = (base / 'Resources/pagkosmia-logotechnia.ico').read_bytes()
reserved, kind, count = struct.unpack_from('<HHH', icon)
assert reserved == 0 and kind == 1 and count > 0, 'Valid ICO required'
for i in range(count):
    size, offset = struct.unpack_from('<II', icon, 6 + 16 * i + 8)
    assert size > 0 and offset + size <= len(icon), 'Invalid icon image range'
print('PASS: uncropped covers, unified five-edition export menu, shared resources and event wiring')

state = read('Services/ReaderState.cs')
for marker in ('Positions', 'Favorites', 'Bookmarks', 'Notes', 'Highlights', 'Collections', 'OpenTabs', 'File.Replace', 'SHA256.HashData'):
    assert marker in state, marker
speech = read('Services/LocalSpeech.cs')
for marker in ('SAPI.SpVoice', 'GetVoices', 'GetCultureInfo(language)'):
    assert marker in speech, marker
assert 'http://' not in speech and 'https://' not in speech
print('PASS: durable reading state, local collections and installed offline speech voices (static)')


# Isolated 1.5 preview: additional source gate, without replacing existing contracts.
import runpy
runpy.run_path(str(Path(__file__).with_name("check_app15_ui_contract.py")), run_name="__main__")
