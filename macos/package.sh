#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
smoke() {
  python3 -c 'import subprocess,sys; subprocess.run([sys.argv[1],"--smoke-test"],check=True,timeout=120)' "$1"
}
case "$(uname -m)" in
  arm64) rid=osx-arm64 ;;
  x86_64) rid=osx-x64 ;;
  *) exit 2 ;;
esac
test "$(uname -s)" = Darwin
test "${EXPECTED_RID:-$rid}" = "$rid"
export MACOSX_DEPLOYMENT_TARGET=14.0
export DOTNET_CLI_TELEMETRY_OPTOUT=1
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
app="$work/stage/DesktopPets.app"
bin="$app/Contents/MacOS"
mkdir -p "$bin" "$app/Contents/Resources" macos/out
dotnet restore macos --locked-mode -p:NuGetAuditMode=all -p:WarningsAsErrors="NU1903%3BNU1904"
dotnet publish macos --no-restore -c Release -r "$rid" --self-contained true -p:PublishSingleFile=true -p:DebugType=None -o "$bin"
clang -fobjc-arc -dynamiclib -Wall -Werror -framework AppKit -framework CoreGraphics -framework ServiceManagement \
  -install_name @rpath/libDesktopPetsBridge.dylib macos/Bridge.m -o "$bin/libDesktopPetsBridge.dylib"
version=$(python3 macos/bundle.py "$app")
chmod +x "$bin/DesktopPets"
for file in "$bin"/*.dylib; do codesign --force --sign - "$file"; done
codesign --force --sign - "$app"
codesign --verify --deep --strict --verbose=2 "$app"
export DESKTOPPETS_TEST_OUTPUT="$PWD/macos/out/previews"
smoke "$bin/DesktopPets"
ln -s /Applications "$work/stage/Applications"
name="DesktopPets-$version-$rid.dmg"
hdiutil create -quiet -volname "DesktopPets $version" -srcfolder "$work/stage" -format UDZO "$work/$name"
hdiutil verify "$work/$name"
mkdir -p "$work/mount"
hdiutil attach -nobrowse -readonly -mountpoint "$work/mount" "$work/$name"
trap 'hdiutil detach "$work/mount" >/dev/null || exit 1; rm -rf "$work"' EXIT
codesign --verify --deep --strict "$work/mount/DesktopPets.app"
smoke "$work/mount/DesktopPets.app/Contents/MacOS/DesktopPets"
cp "$work/$name" macos/out/
(cd macos/out && shasum -a 256 "$name" > SHA256SUMS.txt)
