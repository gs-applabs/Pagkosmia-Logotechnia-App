#!/bin/sh
# Collect the X11, font and compression libraries, fonts and their licences that go
# inside the Linux packages. Run as root in ubuntu:22.04 (oldest supported glibc 2.35):
#   docker run --rm -v "$PWD:/work" ubuntu:22.04 sh /work/tools/linux/collect_native.sh /work/native
set -eu
out=$1
packages="libx11-6 libx11-xcb1 libxcb1 libxau6 libxdmcp6 libbsd0 libmd0 libice6 libsm6 libuuid1 libxext6
 libxrandr2 libxrender1 libxi6 libxfixes3 libxcursor1 libfontconfig1 libfreetype6 libexpat1 libpng16-16
 zlib1g libbrotli1 fonts-dejavu-core"
apt-get update -qq
DEBIAN_FRONTEND=noninteractive apt-get install -y -qq $packages >/dev/null
rm -rf "$out"
mkdir -p "$out/lib" "$out/fonts" "$out/licenses"
for package in $packages; do
    cp "/usr/share/doc/$package/copyright" "$out/licenses/$package.txt"
    # One regular file per soname: copy what each versioned symlink points to under the soname.
    dpkg -L "$package" | grep -E '\.so\.[0-9]+$' | while read -r path; do
        cp -L "$path" "$out/lib/$(basename "$path")"
    done
done
cp /usr/share/fonts/truetype/dejavu/*.ttf "$out/fonts/"
test -f "$out/lib/libX11.so.6" && test -f "$out/lib/libfontconfig.so.1" && test -f "$out/fonts/DejaVuSerif.ttf"
chmod -R a+rX "$out"
