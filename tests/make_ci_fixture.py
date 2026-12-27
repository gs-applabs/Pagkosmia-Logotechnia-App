"""Create a small, intentionally synthetic corpus for CI compilation and smoke tests only.
DO NOT redistribute a build made from this fixture as a real release.
The two "cases" records exist so that the export verifiers run unchanged in CI.
"""
from pathlib import Path
import argparse, json, shutil, struct, zlib

base = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--out', type=Path, default=base / 'PGK.Desktop.Wpf' / 'Data' / 'Corpus')
out = parser.parse_args().out
marker = out / 'CI-FIXTURE.txt'
if out.exists() and any(out.iterdir()) and not marker.exists():
    raise SystemExit(f'Refusing to overwrite a non-fixture library: {out}')
if out.exists():
    shutil.rmtree(out)
(out / 'covers').mkdir(parents=True)
(out / 'figures').mkdir()
(out / 'cases').mkdir()
marker.write_text('Synthetic CI data. Never distribute.\n', encoding='ascii')

def png(path, width, height, rgb):
    def chunk(kind, data):
        return struct.pack('>I', len(data)) + kind + data + struct.pack('>I', zlib.crc32(kind + data))
    rows = b''.join(b'\0' + bytes(rgb) * width for _ in range(height))
    path.write_bytes(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', width, height, 8, 2, 0, 0, 0))
                     + chunk(b'IDAT', zlib.compress(rows, 9)) + chunk(b'IEND', b''))

png(out / 'covers/front.png', 148, 210, (57, 44, 64))
png(out / 'covers/back.png', 148, 210, (184, 154, 101))
# Deliberately different fixture-only optional reader art exercises edition mismatch UI.
png(out / 'covers/reader-back.png', 148, 210, (107, 126, 158))
png(out / 'figures/plate.png', 120, 90, (120, 120, 120))

def work(ident, title, language, blocks, series='ΔΟΚΙΜΗ'):
    original = sum(bool(b.get(language)) for b in blocks)
    aligned = sum(bool(b.get(language)) and bool(b.get('el')) for b in blocks)
    path = ident + '.json'
    target = out / path
    target.parent.mkdir(parents=True, exist_ok=True)
    target.write_text(json.dumps({'blocks': blocks}, ensure_ascii=False), encoding='utf-8')
    return dict(Id=ident, Path=path, Title=title, Author='Δοκιμαστικός', Series=series, Genre='CI', OriginalTitle=title,
                OriginalLanguage=language, Languages=sorted({language, 'el'} | ({'en'} if any(b.get('en') for b in blocks) else set())),
                OriginalBlocks=original, GreekAligned=aligned, GreekBlocks=sum(bool(b.get('el')) for b in blocks),
                Status='CI fixture — μη διανεμητέο', Cover='covers/front.png', BackCover='covers/back.png',
                Source='synthetic', SourceLabel='CI', Intro=[], Timeline=0, Year=0, SortKey=title.lower(), Downloads=[])

blue = [
    {'id': 'h1', 'kind': 'heading', 'en': 'The Blue Carbuncle', 'el': 'Το γαλάζιο πετράδι'},
    {'id': 'p1', 'kind': 'paragraph', 'en': 'I had called upon my friend Sherlock Holmes upon the second morning after Christmas.',
     'el': 'Το δεύτερο πρωινό μετά τα Χριστούγεννα πέρασα από τον φίλο μου.', 'notes': [{'text': 'Μία γιάρδα ισοδυναμεί με τρία πόδια.'}]},
    {'id': 'p2', 'kind': 'paragraph', 'en': 'A synthetic closing line.', 'el': 'Συνθετική καταληκτική γραμμή.'},
]
gold = [
    {'id': 'h1', 'kind': 'heading', 'en': 'Plate', 'el': 'Εικόνα'},
    {'id': 'a1', 'kind': 'figure', 'asset': 'plate.png', 'caption': 'Συνθετική εικόνα'},
    {'id': 'p1', 'kind': 'paragraph', 'en': 'Synthetic text.', 'el': 'Συνθετικό κείμενο.'},
]
triple = [
    {'id': 'h1', 'kind': 'heading', 'fr': 'Essai', 'el': 'Δοκιμή', 'en': 'Trial'},
    {'id': 'p1', 'kind': 'paragraph', 'fr': 'Texte synthétique. ' * 200, 'el': 'Συνθετικό κείμενο. ' * 200, 'en': 'Synthetic text. ' * 200},
    {'id': 'h2', 'kind': 'heading', 'fr': 'Fin', 'el': 'Τέλος', 'en': 'End'},
    {'id': 'p2', 'kind': 'paragraph', 'fr': 'Fin.', 'el': 'Τέλος.', 'en': 'End.'},
]
works = [work('cases/blue', 'Δοκιμή γαλάζιο', 'en', blue), work('cases/gold', 'Δοκιμή εικόνα', 'en', gold),
         work('ci/triple', 'Δοκιμή τρίγλωσση', 'fr', triple)]
for record, year in zip(works, (1801, 1856, 1859)):
    record.update(Year=year, Timeline=1924)  # synthetic dates, not literary assertions
for i in range(117):
    entry = dict(works[0])
    entry.update(Id=f'ci/{i:04}', Path='', Title=f'ΔΟΚΙΜΗ — ΜΗ ΔΙΑΝΕΜΕΤΕ {i}', SortKey=f'δοκιμη {i:04}',
                 OriginalBlocks=0, GreekAligned=0, GreekBlocks=0, Year=0, Timeline=0)
    works.append(entry)
art = {p: p for p in ('covers/front.png', 'covers/back.png', 'figures/plate.png')}
(out / 'wpf-index.json').write_text(json.dumps({'Works': works, 'Artwork': art}, ensure_ascii=False), encoding='utf-8')
print(f'CI fixture: {len(works)} synthetic entries in {out}; never production')
