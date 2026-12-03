# macOS package

This folder contains the files used to turn the Avalonia project into a
self-contained macOS application and a DMG.

## Requirements

- macOS 11 or newer.
- .NET 8 SDK (or newer) installed.
- Xcode command line tools (`codesign`, `hdiutil`). Install them with
  `xcode-select --install` if needed.

## Build

From the repository root:

```bash
chmod +x "DesktopPet.Avalonia/packaging/macos/build-macos.sh"
"DesktopPet.Avalonia/packaging/macos/build-macos.sh" arm64
```

Use `x86_64` for an Intel Mac:

```bash
"DesktopPet.Avalonia/packaging/macos/build-macos.sh" x86_64
```

The script creates:

- `dist/Desktop Pet.app` — self-contained app bundle.
- `dist/Desktop-Pet-osx-arm64.dmg` or `dist/Desktop-Pet-osx-x64.dmg`.

The app is ad-hoc signed, not notarized. It has no Apple Developer ID
signature, so Gatekeeper may warn the first time it is opened. This is expected
without an Apple Developer account.

## Gatekeeper

If macOS blocks the app after downloading it, either right-click the app and
choose **Open**, or remove the quarantine attribute:

```bash
xattr -dr com.apple.quarantine "/Applications/Desktop Pet.app"
```

## No Dock icon

`Info.plist` sets `LSUIElement`, so the app behaves as a menu-bar utility. It
does not show a Dock icon. Use the cat icon in the menu bar to open the menu,
and choose **Exit** to quit.
