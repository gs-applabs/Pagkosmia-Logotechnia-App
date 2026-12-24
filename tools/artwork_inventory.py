"""Per-work inventory of covers, back covers, synopses and illustrations. Read-only.

  artwork_inventory.py CORPUS_DIR [--assets DIR_OR_ZIP ...] --out inventory.md

Presence only: it says nothing about rights, approval, scene matching or print quality.
"""
from pathlib import Path, PurePosixPath
import argparse, json, zipfile


def names(source: Path) -> set[str]:
    if source.is_dir():
        return {p.relative_to(source).as_posix() for p in source.rglob('*') if p.is_file()}
    with zipfile.ZipFile(source) as archive:
        return {n for n in archive.namelist() if not n.endswith('/')}


def found(path: str, artwork: dict, files: set[str]) -> bool:
    wanted = {path, artwork.get(path, path)}
    # Presentation copies (webp) are keyed to their declared source name.
    wanted |= {key for key, value in artwork.items() if value == path}
    return any(f == w or f.endswith('/' + w) for w in wanted if w for f in files)


def inventory(corpus: Path, assets: list[Path]) -> list[dict]:
    index = json.loads((corpus / 'wpf-index.json').read_text(encoding='utf-8-sig'))
    artwork = index.get('Artwork', {})
    files = set().union(*(names(s) for s in [corpus, *assets]))
    rows = []
    for work in index['Works']:
        figures = []
        if work.get('Path'):
            book = corpus / PurePosixPath(work['Path'])
            blocks = json.loads(book.read_text(encoding='utf-8-sig'))['blocks']
            figures = ['figures/' + b.get('asset', '') for b in blocks if b.get('kind') in ('figure', 'art')]

        def state(value):
            return 'none' if not value else 'ok' if found(value, artwork, files) else 'missing'

        synopsis = work.get('Synopsis') or []
        rows.append(dict(
            id=work['Id'], title=work['Title'], text=bool(work.get('Path')),
            cover=state(work.get('Cover')), back=state(work.get('BackCover')),
            synopsis=len(synopsis) == 2 and all(str(x).strip() for x in synopsis),
            figures=len(figures), figures_missing=sum(1 for f in figures if f == 'figures/' or not found(f, artwork, files))))
    return rows


def report(rows: list[dict]) -> str:
    total = lambda test: sum(1 for r in rows if test(r))
    lines = [
        '# Artwork inventory (presence only)', '',
        'Measured on the given corpus, before build-time steps (synopses come from data/visual-staging/synopses).',
        'Presence says nothing about rights, approval, scene matching or print proof.', '',
        f'Works: {len(rows)} (with text: {total(lambda r: r["text"])})', '',
        '| Item | ok | missing file | not declared |', '|---|---:|---:|---:|',
        *[f'| {label} | {total(lambda r: r[key] == "ok")} | {total(lambda r: r[key] == "missing")} | {total(lambda r: r[key] == "none")} |'
          for label, key in (('Cover', 'cover'), ('Back cover', 'back'))], '',
        f'Synopsis present: {total(lambda r: r["synopsis"])} of {len(rows)}',
        f'Illustration references: {sum(r["figures"] for r in rows)}, unresolved: {sum(r["figures_missing"] for r in rows)}',
        f'Works without any illustration: {total(lambda r: r["text"] and not r["figures"])}', '',
        '| Work | Cover | Back | Synopsis | Figures (unresolved) |', '|---|---|---|---|---:|',
        *[f'| {r["id"]} | {r["cover"]} | {r["back"]} | {"yes" if r["synopsis"] else "no"} | {r["figures"]} ({r["figures_missing"]}) |' for r in rows],
    ]
    return '\n'.join(lines) + '\n'


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('corpus', type=Path)
    parser.add_argument('--assets', type=Path, nargs='*', default=[])
    parser.add_argument('--out', type=Path, required=True)
    args = parser.parse_args()
    text = report(inventory(args.corpus, args.assets))
    args.out.write_text(text, encoding='utf-8')
    print(text.split('| Work |')[0])


if __name__ == '__main__':
    main()
