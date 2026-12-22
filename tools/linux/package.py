"""Package a published linux-x64 build as .tar.gz, .deb and .rpm (the latter two need dpkg-deb / rpmbuild).

The packages carry the program only. The library is data: it is read from
/usr/share/pagkosmia-logotechnia/Corpus, --corpus or PGK_CORPUS. A synthetic CI corpus is refused.
"""
from pathlib import Path
import argparse, hashlib, io, shutil, subprocess, tarfile, tempfile

NAME = 'pagkosmia-logotechnia'
ROOT = Path(__file__).resolve().parents[2]
SUMMARY = 'Pagkosmia Logotechnia offline literature reader (preview)'
DESKTOP = """[Desktop Entry]
Type=Application
Name=Pagkosmia Logotechnia
Name[el]=Παγκόσμια Λογοτεχνία
Comment=Offline literature reader
Comment[el]=Ψηφιακή βιβλιοθήκη λογοτεχνίας χωρίς σύνδεση
Exec=pagkosmia-logotechnia
Icon=pagkosmia-logotechnia
Terminal=false
Categories=Education;Literature;
"""
LAUNCHER = """#!/bin/sh
# Use the libraries and fonts shipped inside the package.
here=$(dirname "$(readlink -f "$0")")
export LD_LIBRARY_PATH="$here/native/lib${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"
# The font list needs the real installation path, so it is written per user at start.
cache="${XDG_CACHE_HOME:-$HOME/.cache}/pagkosmia-logotechnia"
mkdir -p "$cache"
cat > "$cache/fonts.conf.$$" <<CONF
<?xml version="1.0"?>
<!DOCTYPE fontconfig SYSTEM "fonts.dtd">
<fontconfig>
 <dir>$here/native/fonts</dir>
 <include ignore_missing="yes">/etc/fonts/fonts.conf</include>
 <cachedir>$cache/fontconfig</cachedir>
</fontconfig>
CONF
mv -f "$cache/fonts.conf.$$" "$cache/fonts.conf"
export FONTCONFIG_FILE="$cache/fonts.conf"
exec "$here/pagkosmia-logotechnia" "$@"
"""


def bundle(published: Path, native: Path, target: Path) -> Path:
    """The program plus its launcher, native libraries, fonts and their licences."""
    for required in ('lib/libX11.so.6', 'lib/libICE.so.6', 'lib/libfontconfig.so.1', 'fonts/DejaVuSerif.ttf', 'licenses'):
        if not (native / required).exists():
            raise SystemExit(f'Incomplete native folder, missing {required}')
    shutil.copytree(published, target)
    shutil.copytree(native, target / 'native')
    (target / 'run.sh').write_text(LAUNCHER, encoding='utf-8', newline='\n')
    return target


def check_payload(published: Path) -> None:
    if not (published / NAME).is_file():
        raise SystemExit(f'Missing executable {NAME} in {published}')
    if any(published.rglob('CI-FIXTURE.txt')) or (published / 'Corpus').exists():
        raise SystemExit('Refusing to package a corpus with the program (fixtures are never distributable)')


def stage(published: Path, target: Path) -> None:
    """The filesystem layout shared by the deb and the rpm."""
    app = target / 'opt' / NAME
    shutil.copytree(published, app)
    for path in app.rglob('*'):
        path.chmod(0o755 if path.is_dir() or path.name in (NAME, 'createdump', 'run.sh') else 0o644)
    bin_dir = target / 'usr' / 'bin'
    bin_dir.mkdir(parents=True)
    (bin_dir / NAME).symlink_to(f'/opt/{NAME}/run.sh')
    apps = target / 'usr' / 'share' / 'applications'
    apps.mkdir(parents=True)
    (apps / f'{NAME}.desktop').write_text(DESKTOP, encoding='utf-8')
    icons = target / 'usr' / 'share' / 'icons' / 'hicolor' / '256x256' / 'apps'
    icons.mkdir(parents=True)
    shutil.copyfile(ROOT / 'PGK.Desktop.Linux' / 'Assets' / f'{NAME}.png', icons / f'{NAME}.png')


def tarball(published: Path, out: Path, version: str) -> Path:
    target = out / f'{NAME}-{version}-linux-x64.tar.gz'

    def mode(info):
        info.uid = info.gid = 0
        info.uname = info.gname = 'root'
        info.mode = 0o755 if info.isdir() or info.name.endswith(('/' + NAME, '/createdump', '.sh')) else 0o644
        return info

    install = ('#!/bin/sh\nset -e\nhere=$(cd "$(dirname "$0")" && pwd)\nprefix=${PREFIX:-$HOME/.local}\n'
               f'mkdir -p "$prefix/opt" "$prefix/bin" "$prefix/share/applications"\nrm -rf "$prefix/opt/{NAME}"\n'
               f'cp -r "$here/app" "$prefix/opt/{NAME}"\nln -sf "$prefix/opt/{NAME}/run.sh" "$prefix/bin/{NAME}"\n'
               f'sed "s|^Exec=.*|Exec=$prefix/bin/{NAME}|" "$here/{NAME}.desktop" > "$prefix/share/applications/{NAME}.desktop"\n'
               f'echo "Installed in $prefix. Remove with uninstall.sh."\n')
    uninstall = ('#!/bin/sh\nset -e\nprefix=${PREFIX:-$HOME/.local}\n'
                 f'rm -rf "$prefix/opt/{NAME}"\nrm -f "$prefix/bin/{NAME}" "$prefix/share/applications/{NAME}.desktop"\n'
                 'echo "Removed. Your reading profile was kept."\n')
    with tarfile.open(target, 'w:gz') as tar:
        base = f'{NAME}-{version}'
        tar.add(published, f'{base}/app', filter=mode)
        for filename, text in (('install.sh', install), ('uninstall.sh', uninstall), (f'{NAME}.desktop', DESKTOP)):
            data = text.encode('utf-8')
            info = mode(tarfile.TarInfo(f'{base}/{filename}'))
            info.size = len(data)
            tar.addfile(info, io.BytesIO(data))
    return target


def deb(published: Path, out: Path, version: str) -> Path:
    target = out / f'{NAME}_{version.replace("-", "~")}_amd64.deb'
    with tempfile.TemporaryDirectory() as temp:
        tree = Path(temp) / 'tree'
        tree.mkdir(mode=0o755)
        stage(published, tree)
        control = tree / 'DEBIAN'
        control.mkdir(mode=0o755)
        (control / 'control').write_text(
            f'Package: {NAME}\nVersion: {version.replace("-", "~")}\nArchitecture: amd64\nSection: education\n'
            'Priority: optional\nMaintainer: GS App Labs <noreply@github.com>\n'
            'Depends: libc6, libstdc++6, libgcc-s1\n'
            f'Description: {SUMMARY}\n Reads an offline library with original, Greek and English text.\n', encoding='utf-8')
        subprocess.run(['dpkg-deb', '--root-owner-group', '--build', str(tree), str(target)], check=True)
    return target


def rpm(published: Path, out: Path, version: str) -> Path:
    with tempfile.TemporaryDirectory() as temp:
        temp = Path(temp)
        tree = temp / 'tree'
        tree.mkdir()
        stage(published, tree)
        spec = temp / f'{NAME}.spec'
        spec.write_text(
            f'Name: {NAME}\nVersion: {version.replace("-", "~")}\nRelease: 1\nSummary: {SUMMARY}\n'
            'License: MIT\nBuildArch: x86_64\nAutoReqProv: no\n'
            'Requires: libstdc++.so.6()(64bit)\nRequires: libgcc_s.so.1()(64bit)\n\n'
            f'%global __os_install_post %{{nil}}\n%global debug_package %{{nil}}\n%global _build_id_links none\n\n'
            '%description\nReads an offline library with original, Greek and English text.\n\n'
            f'%install\ncp -a {tree}/. %{{buildroot}}/\n\n'
            f'%files\n/opt/{NAME}\n/usr/bin/{NAME}\n/usr/share/applications/{NAME}.desktop\n'
            f'/usr/share/icons/hicolor/256x256/apps/{NAME}.png\n', encoding='utf-8')
        subprocess.run(['rpmbuild', '-bb', '--define', f'_topdir {temp}/rpm', str(spec)], check=True)
        built = next((temp / 'rpm' / 'RPMS').rglob('*.rpm'))
        target = out / built.name
        shutil.copy2(built, target)
    return target


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('published', type=Path)
    parser.add_argument('--native', type=Path, required=True, help='folder made by collect_native.sh')
    parser.add_argument('--out', type=Path, required=True)
    parser.add_argument('--version', required=True)
    args = parser.parse_args()
    published = args.published.resolve()
    check_payload(published)
    args.out.mkdir(parents=True, exist_ok=True)
    workspace = tempfile.TemporaryDirectory()
    published = bundle(published, args.native.resolve(), Path(workspace.name) / 'app')
    built = [tarball(published, args.out, args.version)]
    for tool, builder in (('dpkg-deb', deb), ('rpmbuild', rpm)):
        if shutil.which(tool):
            built.append(builder(published, args.out, args.version))
        else:
            print(f'SKIPPED: {tool} is not installed')
    sums = ''.join(f'{hashlib.sha256(p.read_bytes()).hexdigest()}  {p.name}\n' for p in built)
    (args.out / 'SHA256SUMS.txt').write_text(sums, encoding='ascii')
    print(sums, end='')


if __name__ == '__main__':
    main()
