import json,pathlib,sys,xml.etree.ElementTree as ET,re,hashlib
try:
 from .corpus_coverage import count_blocks, require_target
except ImportError:
 from corpus_coverage import count_blocks, require_target
root=pathlib.Path(sys.argv[1]); app=root/'PGK.Desktop.Wpf';site=root/'PGK.Desktop.Wpf/Data/Corpus'
for p in app.rglob('*.xaml'):
 if not {'obj','bin'}&set(p.parts):ET.parse(p)
ET.parse(app/'PGK.Desktop.Wpf.csproj')
code=(app/'MainWindow.xaml.cs').read_text(encoding='utf-8-sig'); xaml=(app/'MainWindow.xaml').read_text(encoding='utf-8-sig')
for h in re.findall(r'(?:Click|KeyDown|Closing|SelectionChanged|TextChanged|Checked|Unchecked|MouseDoubleClick|ScrollChanged)="(\w+)"',xaml):assert re.search(r'\b'+h+r'\s*\(',code),h
cat=json.loads((site/'wpf-index.json').read_text(encoding='utf-8-sig'));inv=json.loads((site/'wpf-inventory.json').read_text(encoding='utf-8-sig'));assert len(cat['Works'])==120;assert len({x['Id'] for x in cat['Works']})==120
for w in cat['Works']:
 if w['Path']:assert hashlib.sha256((site/w['Path']).read_bytes()).hexdigest()==inv['BookHashes'][w['Path']]
 for k in ('Cover','BackCover'):
  if w[k]:assert (site/w[k]).is_file(),w[k]
for a,p in cat['Artwork'].items():assert (site/a).is_file() and (site/p).is_file()
b=json.loads((site/'lupin/barre.json').read_text(encoding='utf-8-sig'));assert len(b['blocks'])==1900 and b['literaryReviewProgress']['round']=='R57' and b['partialLiteraryReview']['round']=='R59'
print('PASS: XML well-formed, event handlers found, 120 unique work keys, 117 book SHA256 matches, all indexed artwork paths, R57 + R59 book metadata. Not a C# compile or WPF runtime test.')

# Derive counts from active corpus rather than hard-coding each translation checkpoint.
original=aligned=0
for w in cat['Works']:
 if not w['Path']:continue
 obj=json.loads((site/w['Path']).read_text(encoding='utf-8-sig')); blocks=obj['blocks']; ids=[b['id'] for b in blocks]
 assert len(ids)==len(set(ids)),w['Id']
 n,el,greek=count_blocks(blocks,w['OriginalLanguage'])
 assert greek==w['GreekBlocks'],w['Id']
 assert n==w['OriginalBlocks'] and el==w['GreekAligned'],w['Id']
 original+=n;aligned+=el
assert original==inv['Counts']['originalBlocks'] and aligned==inv['Counts']['alignedGreekBlocks']
target=json.loads((root/'data/application-integration-target.json').read_text(encoding='utf-8-sig'))
require_target(original,aligned,target)
barnett=json.loads((site/'lupin/barnett.json').read_text(encoding='utf-8-sig'));assert len(barnett['blocks'])==1766
assert all(b.get('el') for b in barnett['blocks'] if b.get('chapter') in (1,2,3,4))
print(f'PASS active source: {aligned}/{original} aligned Greek blocks; Barnett first four stories preserved.')
