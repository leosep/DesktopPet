# Desktop Pet

A small pixel-art cat that lives on your desktop. The cat walks around, chases
the mouse, naps when you are away, grooms itself, and reacts when you click or
drag it.

This repository contains two implementations of the same idea:

| Project | Platform | Stack | Notes |
| --- | --- | --- | --- |
| `DesktopPet/` | Windows 10/11 | WinForms + GDI+ | Lowest memory footprint, native Win32 window behavior. |
| `DesktopPet.Avalonia/` | Windows and macOS | Avalonia 11 + Skia | Cross-platform port with the same art, animation set, and state machine. Includes macOS app/DMG scripts. |

All user-facing strings, comments, and documentation are in English.

## The real cat

This project is a small tribute to my own cat: the fluffy black and brown cat
with the white chest and paws that inspired the pixel-art sprite.

<img src="docs/my-cat.jpg" alt="My cat lying on a gray sofa" width="520">

## Download

Prebuilt packages are in the [`installers/`](installers) folder. The Windows
package is version 1.0.1. The macOS packages are still version 1.0.0 and do not
include the 1.0.1 fixes yet.

| System | Download | Install |
| --- | --- | --- |
| Windows 10/11 (x64) | [DesktopPet-win-x64.zip](https://github.com/leosep/DesktopPet/raw/main/installers/DesktopPet-win-x64.zip) | Unzip the file and run `DesktopPet.exe`. |
| macOS Apple Silicon (M1/M2/M3/M4) | [Desktop-Pet-osx-arm64.zip](https://github.com/leosep/DesktopPet/raw/main/installers/Desktop-Pet-osx-arm64.zip) | Unzip, drag to **Applications**, then click **Open Anyway** in System Settings if macOS asks. |
| macOS Intel | [Desktop-Pet-osx-x64.zip](https://github.com/leosep/DesktopPet/raw/main/installers/Desktop-Pet-osx-x64.zip) | Unzip, drag to **Applications**, then click **Open Anyway** in System Settings if macOS asks. |

The Windows download is the lightweight WinForms build and is self-contained.
The macOS downloads are self-contained application bundles and do not require
the .NET runtime on the destination Mac.

### Windows SmartScreen

The Windows executable is not code-signed. If SmartScreen shows a warning,
choose **More info** and then **Run anyway**.

### Install on macOS (graphical steps)

The macOS builds are ad-hoc signed and not notarized. macOS blocks them the
first time, so it shows a warning. This is expected and the app is not
damaged. No Terminal is needed.

1. Double-click the downloaded `.zip` to extract it.
2. Drag **Desktop Pet.app** into the **Applications** folder.
3. Open **Applications** and double-click **Desktop Pet**. macOS shows a
   warning; click **Done**.
4. Open the Apple menu → **System Settings** → **Privacy & Security**.
5. Scroll down to the security section.
6. Next to the message about Desktop Pet, click **Open Anyway**.
7. Confirm with Touch ID or your password, then click **Open**.

On macOS 13 and 14 you can instead right-click the app in Finder, choose
**Open**, and confirm. On recent macOS versions the System Settings route is
the reliable one.

After this confirmation, the app starts normally. It runs as a menu-bar
utility (`LSUIElement`), so it has no Dock icon. Use the cat icon in the menu
bar and choose **Exit** to quit.

The zip also contains `Install.command` and `README.txt`. `Install.command` is
optional; double-clicking it opens Terminal and performs the same local
signature fix automatically for users who prefer that.

### macOS troubleshooting (advanced)

Only if macOS says **“the app is damaged and can't be opened”**, or the app
does not start after the graphical steps, the signature or permissions did not
survive the download. This is the one case that needs Terminal:

```bash
cd ~/Downloads/Desktop-Pet-osx-arm64   # or the folder where you unzipped it
xattr -cr "Desktop Pet.app"
chmod +x "Desktop Pet.app/Contents/MacOS/DesktopPet"
codesign --force --deep --sign - "Desktop Pet.app"
open "Desktop Pet.app"
```

If the app is already in `/Applications`, use the full path instead:

```bash
xattr -cr "/Applications/Desktop Pet.app"
chmod +x "/Applications/Desktop Pet.app/Contents/MacOS/DesktopPet"
codesign --force --deep --sign - "/Applications/Desktop Pet.app"
open "/Applications/Desktop Pet.app"
```

What each command does:

- `xattr -cr` removes the quarantine flag and any other extended attributes.
- `chmod +x` restores the executable permission, in case the unzip tool lost it.
- `codesign --force --deep --sign -` applies an ad-hoc signature locally. This
  is the step Apple Silicon requires and it does not need a developer account.
- `open` starts the app.

Check the result with:

```bash
codesign --verify --deep --strict --verbose=2 "Desktop Pet.app"
spctl --assess --type execute --verbose=4 "Desktop Pet.app"
```

`spctl` is expected to report `rejected` because the app is not notarized. The
app can still run after the quarantine flag is removed.

As a last resort, Gatekeeper can be disabled system-wide:

```bash
sudo spctl --master-disable
```

Open the app, then turn Gatekeeper back on:

```bash
sudo spctl --master-enable
```

Disabling Gatekeeper reduces the security of the whole system, so use it only
if the options above fail and re-enable it immediately afterwards.

### Error log

Desktop Pet keeps running after an unexpected error and records it in a small
log file. Attach it when reporting a problem:

- Windows: `%LOCALAPPDATA%\DesktopPet\error.log`
- Avalonia version on macOS:
  `~/Library/Application Support/DesktopPet/error-avalonia.log`
- Avalonia version on Windows: `%LOCALAPPDATA%\DesktopPet\error-avalonia.log`

## Features

- Procedurally generated 48x48 pixel-art cat. No external sprite sheet is
  required at runtime.
- Nine animations: idle, walk, run, pounce, sleep, groom, scratch, spooked, and
  meow, each with mirrored frames.
- Crisp nearest-neighbour scaling at 2x into a 96x96 window.
- Transparent, borderless, always-on-top window that stays out of the taskbar
  or Dock.
- Tray icon / menu-bar icon with the same commands as the right-click menu.
- Finite state machine with:
  - free roaming around the current monitor working area;
  - cursor chasing with walk, run, and pounce behavior;
  - sleep mode and automatic sleep after 75 seconds of cursor inactivity;
  - spooked reaction when the cursor moves very quickly nearby.
- Drag with the left mouse button, click for a meow, right-click for the menu.
- Working-area clamping keeps the cat above the taskbar or Dock.
- Renders only when the animation frame, state, or direction changes.

## Controls

| Action | Result |
| --- | --- |
| Left click | Meow / greet |
| Left drag | Pick up and move the cat |
| Right click | Open the context menu |
| Tray icon or menu-bar icon | Open the same commands |
| **Chase cursor** | The cat follows and pounces near the pointer |
| **Free roam** | The cat wanders, grooms, scratches, and sleeps on its own |
| **Sleep** | The cat goes to sleep until you wake it |
| **Groom** | Play the grooming animation |
| **Say hi** | Play the meow animation |
| **Exit** | Quit the application |

Moving the mouse after the cat has fallen asleep wakes it up. A fast mouse
movement close to the cat can also spook it.

## Requirements

- .NET 8 SDK or newer.
- Windows 10/11 for `DesktopPet/`.
- macOS 11 or newer for the packaged Avalonia app.
- The Avalonia project can also run on Windows.

## Run on Windows

Windows-only WinForms version:

```powershell
dotnet run --project DesktopPet/DesktopPet.csproj
```

Release build:

```powershell
dotnet build DesktopPet/DesktopPet.csproj -c Release
```

The executable is written to:

```text
DesktopPet/bin/Release/net8.0-windows/DesktopPet.exe
```

Cross-platform Avalonia version on Windows:

```powershell
dotnet run --project DesktopPet.Avalonia/DesktopPet.Avalonia.csproj
```

## Run the Avalonia version on macOS

For development, with the .NET 8 SDK installed:

```bash
dotnet run --project DesktopPet.Avalonia/DesktopPet.Avalonia.csproj
```

For a standalone application, use the packaging script described below. The
script produces a self-contained app bundle, so the destination Mac does not
need the .NET runtime installed.

## Build a macOS app and DMG

The packaging files are in `DesktopPet.Avalonia/packaging/macos/`.

```bash
chmod +x "DesktopPet.Avalonia/packaging/macos/build-macos.sh"
"DesktopPet.Avalonia/packaging/macos/build-macos.sh" arm64
```

Use `x86_64` on an Intel Mac:

```bash
"DesktopPet.Avalonia/packaging/macos/build-macos.sh" x86_64
```

Outputs:

```text
dist/Desktop Pet.app
dist/Desktop-Pet-osx-arm64.dmg   (or Desktop-Pet-osx-x64.dmg)
```

The bundle uses `LSUIElement`, so it runs as a menu-bar utility without a Dock
icon. Use the cat icon in the menu bar and choose **Exit** to quit.

### Signing and Gatekeeper

The script applies an ad-hoc signature so the app can run on Apple Silicon
without a paid developer account. It is not signed with a Developer ID and is
not notarized. If macOS blocks the app after downloading it:

1. Right-click the app and choose **Open**, or
2. Remove the quarantine attribute:

```bash
xattr -dr com.apple.quarantine "/Applications/Desktop Pet.app"
```

A fully warning-free distribution would require an Apple Developer account, a
Developer ID Application certificate, and notarization with `notarytool`.

## Project structure

```text
.
├── DesktopPet/                         Windows WinForms implementation
│   ├── DesktopPet.csproj
│   ├── Program.cs                      Entry point and single-instance guard
│   ├── PetForm.cs                      Transparent topmost window, tray, input
│   ├── PetBrain.cs                     Finite state machine and movement
│   ├── PetState.cs                     State, mode, and face enums
│   ├── CatRenderer.cs                  Procedural pixel-art cat
│   ├── SpriteFactory.cs                Builds animation clips in memory
│   ├── SpriteCatalog.cs                Maps states to clips
│   ├── AnimationClip.cs                Right/left frame storage
│   ├── PixelCanvas.cs                  Software pixel rasterizer
│   ├── ErrorLog.cs                     Best-effort error log file
│   └── NativeMethods.cs                Win32 cursor/window/icon helpers
│
├── DesktopPet.Avalonia/                Cross-platform Avalonia implementation
│   ├── DesktopPet.Avalonia.csproj
│   ├── Program.cs                      Entry point and single-instance guard
│   ├── App.cs                          Avalonia application bootstrap
│   ├── PetWindow.cs                    Transparent topmost window, menus, input
│   ├── PetBrain.cs                     Shared state-machine design
│   ├── PetState.cs
│   ├── CatRenderer.cs
│   ├── SpriteFactory.cs
│   ├── SpriteCatalog.cs
│   ├── AnimationClip.cs
│   ├── PixelCanvas.cs
│   ├── GlobalCursor.cs                 Windows/macOS cursor position
│   ├── ErrorLog.cs
│   ├── app.manifest                    Windows DPI awareness
│   └── packaging/macos/
│       ├── Info.plist
│       ├── build-macos.sh
│       └── README.md
│
├── installers/                         Prebuilt Windows and macOS packages
├── docs/
│   └── my-cat.jpg                      Photo of the real cat
├── Sprites/                            Optional art reference image
├── README.md
└── .gitignore
```

## How it works

### Art pipeline

`CatRenderer` draws each frame from hard-edged primitives on a 48x48
`PixelCanvas`. A one-pixel outline pass runs over the silhouette, then the
canvas is converted to a premultiplied BGRA bitmap and mirrored for the left
direction. Everything is generated in memory at startup.

The WinForms version uses `System.Drawing.Bitmap`; the Avalonia version uses
`WriteableBitmap`. Both draw the 48x48 frame into a 96x96 window with nearest
neighbour interpolation.

### Window behavior

- WinForms uses `TransparencyKey`, `FormBorderStyle.None`, `TopMost`,
  `ShowInTaskbar = false`, `WS_EX_NOACTIVATE`, and `WS_EX_TOOLWINDOW`.
- Avalonia uses a transparent, borderless `Window` with
  `Topmost = true`, `ShowInTaskbar = false`, and
  `TransparencyLevelHint = Transparent`. On Windows it also applies
  `WS_EX_NOACTIVATE` and reasserts the topmost z-order after showing.
- macOS and Windows keep the pet out of the Dock/taskbar. The tray icon is the
  main way to reach the commands.

### Cursor tracking

- Windows: `GetCursorPos`.
- macOS: `CGEventGetLocation` from CoreGraphics. The result is converted from
  display points to the pixel coordinate space reported by Avalonia.
- Other platforms: the last pointer position seen by the window is used as a
  fallback.

### Timing and memory

The animation timer runs at 50 ms (20 FPS). While sleeping it slows to 150 ms.
Painting is skipped unless the frame, state, flip, or visibility actually
changes.

Approximate Windows measurements from a Release build:

- WinForms version: about 13 MB private memory and roughly 15–25 MB working set
  after the initial trim.
- Avalonia version: about 49 MB private memory and roughly 90 MB working set,
  because the Avalonia/Skia stack is larger.

The WinForms version is the better choice if memory use is the priority. The
Avalonia version is the cross-platform choice.

## Known limitations

- The macOS build is ad-hoc signed and not notarized, so Gatekeeper may ask for
  confirmation on first launch.
- The macOS cursor conversion uses the primary display scale. On mixed-DPI
  multi-monitor arrangements the pointer may be slightly offset on the
  secondary display.
- The transparent window uses a rectangular hit area. Clicks on transparent
  corners of the 96x96 window still reach the pet.
- No sound is played; the meow and sound marks are visual only.
- The Avalonia version is heavier than the WinForms version by design.
