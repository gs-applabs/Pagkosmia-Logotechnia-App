"""Download exact, reviewed PGK corpus assets from canonical PUBLIC Releases.

No authentication, private fallback or execution. A successful download is
byte verification only, never editorial, rights or installer certification.
"""
import argparse
import hashlib
from pathlib import Path
import tempfile
import urllib.request
import shutil

REPO = "gs-applabs/Pagkosmia-Logotechnia-App"
ASSETS = {
    "full": ("pgk-archive-data-r260","PGK-R260-data.zip",322818484,
             "9f216e9a61103398598e45fcac3ae24641a353b357dcfd0e9387b418377d9ff0"),
    "text": ("pgk-archive-data-r260","PGK-R260-translations.zip",24843460,
             "95f8c9ba1c6e2c15f86b70544c8aba87c29ce949454ee4f07974f50ef10f12f7"),
    "seed": ("pgk-review-seed-s182b","PGK-R376-S182B-review-candidate.zip",None,
             "1b42541a1cd3c7c24e02df0477bc1ed6b3f3eefb7d2e8f2e2508bb966ed0a6ef"),
}

def fetch(kind, directory):
    tag,name,size,expected = ASSETS[kind]
    directory = Path(directory)
    dest = directory/name
    if dest.exists():
        raise FileExistsError(str(dest))
    url = f"https://github.com/{REPO}/releases/download/{tag}/{name}"
    req = urllib.request.Request(url,headers={"User-Agent":"PGK-public-corpus/1.0"})
    with tempfile.TemporaryDirectory(prefix="pgk-public-fetch-",dir=directory) as tmp:
        staged = Path(tmp)/name
        h = hashlib.sha256()
        total = 0
        with urllib.request.urlopen(req,timeout=120) as response, staged.open("xb") as f:
            while chunk := response.read(1024*1024):
                total += len(chunk)
                if total > (size if size is not None else 1024*1024*1024):
                    raise ValueError("Public corpus exceeds expected size")
                h.update(chunk)
                f.write(chunk)
        if (size is not None and total != size) or h.hexdigest()!=expected:
            raise ValueError("Public corpus SHA-256 or size mismatch")
        try:
            with dest.open("xb") as out:
                try:
                    with staged.open("rb") as source:
                        shutil.copyfileobj(source,out)
                except BaseException:
                    out.close()
                    dest.unlink(missing_ok=True)
                    raise
        except FileExistsError:
            raise
    return dest

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--kind",choices=ASSETS,required=True)
    p.add_argument("--output",type=Path,required=True,help="Existing temporary working directory")
    args=p.parse_args()
    print(fetch(args.kind,args.output))

if __name__=="__main__":
    main()
