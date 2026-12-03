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

The app is not notarized, so macOS blocks it on the first launch. This is
expected and the app is not damaged. The first launch can be allowed from the
graphical interface:

1. Double-click **Desktop Pet.app** once and click **Done** on the warning.
2. Open the Apple menu → **System Settings** → **Privacy & Security**.
3. Scroll down and click **Open Anyway** next to the Desktop Pet message.
4. Confirm with Touch ID or the account password, then click **Open**.

On macOS 13 and 14 you can also right-click the app in Finder, choose
**Open**, and confirm.

Only if macOS says **“the app is damaged and can't be opened”**, re-apply the
signature from Terminal:

```bash
cd "dist"
xattr -cr "Desktop Pet.app"
chmod +x "Desktop Pet.app/Contents/MacOS/DesktopPet"
codesign --force --deep --sign - "Desktop Pet.app"
open "Desktop Pet.app"
```

If the app is in `/Applications`, use
`/Applications/Desktop Pet.app` in the commands above.

As a last resort only, Gatekeeper can be disabled temporarily:

```bash
sudo spctl --master-disable
# open the app, then re-enable it
sudo spctl --master-enable
```

Disabling Gatekeeper lowers system security. Prefer the **Open Anyway** button
or the `xattr`/`codesign` commands.

## No Dock icon

`Info.plist` sets `LSUIElement`, so the app behaves as a menu-bar utility. It
does not show a Dock icon. Use the cat icon in the menu bar to open the menu,
and choose **Exit** to quit.
