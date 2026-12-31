#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
destination="${1:-$PWD/build}"
mkdir -p "$destination"
destination="$(cd "$destination" && pwd)"
scratch="$(mktemp -d)"
trap 'rm -rf "$scratch"' EXIT
app="$scratch/Wallseum.app"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"

sdk="$(xcrun --sdk macosx --show-sdk-path)"
if [[ -d "$(dirname "$sdk")/MacOSX26.5.sdk" ]]; then
    sdk="$(dirname "$sdk")/MacOSX26.5.sdk"
fi
xcrun swiftc -sdk "$sdk" -target "$(uname -m)-apple-macos15.0" -swift-version 5 -O \
    -module-cache-path "$scratch/modules" -parse-as-library SanatMasaustu.swift Themes.swift MuseumWindow.swift -o "$app/Contents/MacOS/Wallseum"
cp Info.plist "$app/Contents/Info.plist"
cp Art/*.jpg Previews/*.jpg Catalog.json "$app/Contents/Resources/"
# Motifler isteğe bağlı: klasör yoksa uygulama kendi çizdiği süslemeleri kullanır.
if compgen -G "Motifs/*.jpg" > /dev/null; then cp Motifs/*.jpg "$app/Contents/Resources/"; fi
plutil -lint "$app/Contents/Info.plist"
codesign --force --sign - "$app"
codesign --verify --deep --strict "$app"
cp -RX "$app" "$destination/"
