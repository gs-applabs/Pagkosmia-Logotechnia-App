"""Read-only editorial asset audit. Does not infer approval from an intro or create art."""
import collections, hashlib, json, pathlib, sys
from PIL import Image
root=pathlib.Path(sys.argv[1]);site=root/'PGK.Desktop.Wpf/Data/Corpus';catalog=json.loads((site/'wpf-index.json').read_text());works=catalog['Works']
images={};groups=collections.defaultdict(list);missing=[]
for original,fallback in catalog['Artwork'].items():
    for path in (original,fallback):
        if path in images:continue
        with Image.open(site/path) as im:
            im.load(); images[path]={'width':im.width,'height':im.height,'format':im.format,'sha256':hashlib.sha256((site/path).read_bytes()).hexdigest()}
    groups[images[original]['sha256']].append(original)
for w in works:
    findings=[]
    if not w['Cover']:findings.append('missing_cover')
    if not w['BackCover']:findings.append('missing_back_cover_image')
    if len(w['Intro'])<2:findings.append('fewer_than_two_intro_paragraphs')
    if not w['Path']:findings.append('missing_book_file')
    if findings:missing.append({'id':w['Id'],'title':w['Title'],'findings':findings})
report={'workEntries':len(works),'mappedArtwork':len(catalog['Artwork']),'decodedUniqueFiles':len(images),'withCover':sum(bool(w['Cover']) for w in works),'withBackCoverImage':sum(bool(w['BackCover']) for w in works),'withTwoOrMoreIntroParagraphs':sum(len(w['Intro'])>=2 for w in works),'missingBookFiles':sum(not w['Path'] for w in works),'images':images,'identicalOriginalAssetGroups':[g for g in groups.values() if len(g)>1],'findings':missing,'scope':'File and decode audit only; does not establish artistic correctness, approved backcover synopsis, series logo or rights.'}
pathlib.Path(sys.argv[2]).write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8');print({k:v for k,v in report.items() if isinstance(v,int)})
