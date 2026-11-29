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

# Without the key the DLL cannot connect to HypeRate: never pack such a build by accident.
if [ -z "${HYPERATE_API_KEY:-}" ] && [ ! -s hyperate-api-key.txt ] && [ "${ALLOW_NO_KEY:-}" != 1 ]; then
  echo "No HypeRate API key (HYPERATE_API_KEY or hyperate-api-key.txt); set ALLOW_NO_KEY=1 to pack anyway" >&2
  exit 1
fi

dotnet build src/SusRate/SusRate.csproj -c Release

rm -rf "$WORK" "$OUT"
mkdir -p "$WORK/pkg" dist
curl -fsSL "$BEPINEX_URL" -o "$WORK/bepinex.zip"
unzip -q "$WORK/bepinex.zip" -d "$WORK/raw"

# Layout in the game folder: only the loader (winhttp.dll + doorstop_config.ini) sits next to
# "Among Us.exe", everything else lives in one SusRate folder that is easy to find and remove.
mkdir -p "$WORK/pkg/SusRate"
cp "$WORK/raw/winhttp.dll" "$WORK/pkg/"
sed -e 's#^target_assembly = .*#target_assembly = SusRate\\BepInEx\\core\\BepInEx.Unity.IL2CPP.dll#' \
    -e 's#^coreclr_path = .*#coreclr_path = SusRate\\dotnet\\coreclr.dll#' \
    -e 's#^corlib_dir = .*#corlib_dir = SusRate\\dotnet#' \
    "$WORK/raw/doorstop_config.ini" > "$WORK/pkg/doorstop_config.ini"
grep -q 'SusRate\\BepInEx\\core' "$WORK/pkg/doorstop_config.ini" || { echo "doorstop_config.ini not rewritten" >&2; exit 1; }
mv "$WORK/raw/BepInEx" "$WORK/raw/dotnet" "$WORK/pkg/SusRate/"
cp "$WORK/raw/changelog.txt" "$WORK/pkg/SusRate/BepInEx-changelog.txt"
cp "$WORK/raw/.doorstop_version" "$WORK/pkg/SusRate/" 2>/dev/null || true
mkdir -p "$WORK/pkg/SusRate/BepInEx/plugins"
cp src/SusRate/bin/Release/net6.0/SusRate.dll "$WORK/pkg/SusRate/BepInEx/plugins/"
cp packaging/INSTALL.txt "$WORK/pkg/SusRate/INSTALL.txt"
cp LICENSE "$WORK/pkg/SusRate/LICENSE.txt"

if command -v zip >/dev/null; then
  (cd "$WORK/pkg" && zip -qr "../../$(basename "$OUT")" .)
elif [ -x /c/Windows/System32/tar.exe ]; then
  # Git Bash on Windows has no zip; Windows' own bsdtar writes a standard ZIP.
  (cd "$WORK/pkg" && /c/Windows/System32/tar.exe -a -cf "../../$(basename "$OUT")" *)
else
  echo "Need zip (or Windows tar.exe) to pack" >&2; exit 1
fi
rm -rf "$WORK"
echo "Packed $OUT (BepInEx be.$BEPINEX_BUILD + SusRate $VERSION)"
