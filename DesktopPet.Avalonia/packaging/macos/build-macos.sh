#!/usr/bin/env bash
set -euo pipefail

# Builds a self-contained macOS app bundle and a DMG.
# Run this script on macOS with the .NET 8 SDK installed.
#
# Usage:
#   ./build-macos.sh [arm64|x86_64]
#
# Without an argument the script uses the architecture of the current Mac.

if [[ "$(uname -s)" != "Darwin" ]]; then
  echo "This script must run on macOS." >&2
  exit 1
fi

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_DIR="$(cd "${SCRIPT_DIR}/../.." && pwd)"
REPO_DIR="$(cd "${PROJECT_DIR}/.." && pwd)"

ARCH="${1:-$(uname -m)}"
case "${ARCH}" in
  arm64|aarch64)
    RID="osx-arm64"
    ;;
  x86_64|amd64)
    RID="osx-x64"
    ;;
  *)
    echo "Usage: $0 [arm64|x86_64]" >&2
    exit 1
    ;;
esac

PUBLISH_DIR="${PROJECT_DIR}/artifacts/publish/${RID}"
APP_DIR="${REPO_DIR}/dist/Desktop Pet.app"
DMG_ROOT="${REPO_DIR}/dist/dmg-root"
DMG_PATH="${REPO_DIR}/dist/Desktop-Pet-${RID}.dmg"

echo "Publishing ${RID}..."
rm -rf "${PUBLISH_DIR}" "${APP_DIR}" "${DMG_ROOT}" "${DMG_PATH}"
dotnet publish "${PROJECT_DIR}/DesktopPet.Avalonia.csproj" \
  -c Release \
  -r "${RID}" \
  --self-contained true \
  -p:DebugType=None \
  -p:DebugSymbols=false \
  -p:PublishTrimmed=false \
  -o "${PUBLISH_DIR}"

echo "Assembling app bundle..."
mkdir -p "${APP_DIR}/Contents/MacOS" "${APP_DIR}/Contents/Resources"
cp -R "${PUBLISH_DIR}/." "${APP_DIR}/Contents/MacOS/"
cp "${SCRIPT_DIR}/Info.plist" "${APP_DIR}/Contents/Info.plist"
chmod +x "${APP_DIR}/Contents/MacOS/DesktopPet"

if [[ -f "${SCRIPT_DIR}/AppIcon.icns" ]]; then
  cp "${SCRIPT_DIR}/AppIcon.icns" "${APP_DIR}/Contents/Resources/AppIcon.icns"
fi

# An ad-hoc signature is enough to run locally on Apple Silicon. It is not a
# Developer ID signature and the app is not notarized.
echo "Applying ad-hoc signature..."
codesign --force --deep --sign - "${APP_DIR}"
codesign --verify --deep --strict "${APP_DIR}"

echo "Creating DMG..."
mkdir -p "${DMG_ROOT}"
cp -R "${APP_DIR}" "${DMG_ROOT}/"
ln -s /Applications "${DMG_ROOT}/Applications"
hdiutil create \
  -volname "Desktop Pet" \
  -srcfolder "${DMG_ROOT}" \
  -ov \
  -format UDZO \
  "${DMG_PATH}"
rm -rf "${DMG_ROOT}"

echo
echo "Done:"
echo "  App: ${APP_DIR}"
echo "  DMG: ${DMG_PATH}"
echo
echo "Because the app is not notarized, macOS may show a Gatekeeper warning."
echo "If needed, remove the quarantine attribute after copying it to /Applications:"
echo "  xattr -dr com.apple.quarantine \"/Applications/Desktop Pet.app\""
