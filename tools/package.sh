#!/usr/bin/env bash
# Builds SusRate and packs a drop-in ZIP (BepInEx + SusRate) for CurseForge and GitHub releases.
# Usage: tools/package.sh            → dist/SusRate-v<version>-x64.zip
set -euo pipefail
cd "$(dirname "$0")/.."

# BepInEx runtime that current Among Us (Steam/Epic/MS Store, x64) needs.
BEPINEX_BUILD=785
BEPINEX_URL="https://builds.bepinex.dev/projects/bepinex_be/785/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.785%2B6abdba4.zip"

VERSION=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' src/SusRate/SusRate.csproj)
OUT="dist/SusRate-v${VERSION}-x64.zip"
WORK="dist/work"

dotnet build src/SusRate/SusRate.csproj -c Release

rm -rf "$WORK" "$OUT"
mkdir -p "$WORK/pkg" dist
curl -fsSL "$BEPINEX_URL" -o "$WORK/bepinex.zip"
unzip -q "$WORK/bepinex.zip" -d "$WORK/pkg"
mkdir -p "$WORK/pkg/BepInEx/plugins"
cp src/SusRate/bin/Release/net6.0/SusRate.dll "$WORK/pkg/BepInEx/plugins/"
cp packaging/INSTALL.txt "$WORK/pkg/SusRate-INSTALL.txt"
cp LICENSE "$WORK/pkg/SusRate-LICENSE.txt"

(cd "$WORK/pkg" && zip -qr "../../$(basename "$OUT")" .)
rm -rf "$WORK"
echo "Packed $OUT (BepInEx be.$BEPINEX_BUILD + SusRate $VERSION)"
