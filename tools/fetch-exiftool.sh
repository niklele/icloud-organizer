#!/usr/bin/env bash
# Downloads the Perl build of ExifTool that tools/exiftool.json pins into .tools/exiftool/linux.
# It needs curl, python3, tar, and sha256sum. Running ExifTool needs perl.
set -euo pipefail

repo="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
pin="$repo/tools/exiftool.json"
# read_pin KEY... prints the value at that path in tools/exiftool.json.
read_pin() {
    python3 -c 'import json, sys
d = json.load(open(sys.argv[1]))
for key in sys.argv[2:]:
    d = d[key]
print(d)' "$pin" "$@"
}

version="$(read_pin version)"
url="$(read_pin linux url)"
sha256="$(read_pin linux sha256)"
target="$repo/.tools/exiftool/linux"

if [[ -f "$target/VERSION" && "$(cat "$target/VERSION")" == "$version" ]]; then
    echo "ExifTool $version is already in .tools/exiftool/linux"
    exit 0
fi

tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
curl -fsSL -o "$tmp/exiftool.tar.gz" "$url"
echo "$sha256  $tmp/exiftool.tar.gz" | sha256sum --check --status \
    || { echo "SHA-256 mismatch for $url" >&2; exit 1; }

tar -xzf "$tmp/exiftool.tar.gz" -C "$tmp"
rm -rf "$target"
mkdir -p "$target"
mv "$tmp/Image-ExifTool-$version/exiftool" "$tmp/Image-ExifTool-$version/lib" "$target/"
printf '%s' "$version" > "$target/VERSION"
echo "Installed ExifTool $version into .tools/exiftool/linux"
