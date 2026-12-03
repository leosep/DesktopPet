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

## Gatekeeper and forced installation

The app is not notarized, so macOS may say that the developer cannot be
verified or that the app is damaged. Unzip it first, then force a local ad-hoc
signature:

```bash
cd "dist"
xattr -cr "Desktop Pet.app"
chmod +x "Desktop Pet.app/Contents/MacOS/DesktopPet"
codesign --force --deep --sign - "Desktop Pet.app"
open "Desktop Pet.app"
```

If the app is in `/Applications`, use
`/Applications/Desktop Pet.app` in the commands above.

You can also try to open the app once and then allow it from
**System Settings → Privacy & Security → Open Anyway**.

As a last resort only, Gatekeeper can be disabled temporarily:

```bash
sudo spctl --master-disable
# open the app, then re-enable it
sudo spctl --master-enable
```

Disabling Gatekeeper lowers system security. Prefer the `xattr`/`codesign`
commands or the **Open Anyway** button.

## No Dock icon

`Info.plist` sets `LSUIElement`, so the app behaves as a menu-bar utility. It
does not show a Dock icon. Use the cat icon in the menu bar to open the menu,
and choose **Exit** to quit.
