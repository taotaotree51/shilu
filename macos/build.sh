#!/bin/bash
set -euo pipefail
app=build/Shilu.app
bin="$app/Contents/MacOS"
res="$app/Contents/Resources"
cp macos/Info.plist "$app/Contents/"
plutil -lint "$app/Contents/Info.plist"
for arch in arm64 x86_64; do
  xcrun swiftc -swift-version 5 -parse-as-library -O -whole-module-optimization -target "$arch-apple-macos14.0" -sdk "$(xcrun --sdk macosx --show-sdk-path)" macos/*.swift -o "build/Shilu-$arch"
done
lipo -create build/Shilu-arm64 build/Shilu-x86_64 -output "$bin/Shilu"
for file in "$bin/Shilu" "$bin/uv"; do
  lipo -info "$file"
  lipo "$file" -verify_arch arm64 x86_64
done
mkdir -p build/Shilu.iconset
for size in 16 32 128 256 512; do
  sips -z "$size" "$size" src/Shilu.png --out "build/Shilu.iconset/icon_${size}x${size}.png" >/dev/null
  sips -z "$((size*2))" "$((size*2))" src/Shilu.png --out "build/Shilu.iconset/icon_${size}x${size}@2x.png" >/dev/null
done
iconutil -c icns build/Shilu.iconset -o "$res/Shilu.icns"
codesign --force --sign - "$app"
codesign --verify --deep --strict --verbose=2 "$app"
"$bin/Shilu" --self-test
printf '%s\n' '{"mode":"profile","input":"https://space.bilibili.com/12345"}' | \
  "$HOME/Library/Application Support/Shilu/runtime/bin/python" -I -u "$res/engine.py" | grep -F '12345'
ls "$res"/uv-*
mkdir -p build/volume
ditto "$app" build/volume/Shilu.app
ln -s /Applications build/volume/Applications
cp macos/Readme.txt build/volume/
cd build
dmg=Shilu-v1.0.1-macOS-universal.dmg
hdiutil create -volname Shilu -srcfolder volume -format UDZO -ov "$dmg"
hdiutil verify "$dmg"
shasum -a 256 "$dmg" > "$dmg.sha256"
cat "$dmg.sha256"
