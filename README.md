# LiteCross

**English** | [Русский](README.ru.md)

**Website:** https://gikul78-bot.github.io/Litecross-Project/ · **Download:** https://github.com/gikul78-bot/Litecross-Project/releases/latest

LiteCross is a lightweight external crosshair overlay for Windows 10/11 with a dark, Crosshair X–inspired interface. It was built with **Rob Run** in mind, but it works on top of any window running in borderless or windowed-fullscreen mode.

The crosshair is drawn by the app itself in its own transparent, layered, click-through window placed above other windows. LiteCross **does not touch the game**: no injection, no memory reading, no hooks, no drivers and no anti-cheat bypass. The overlay window is transparent to mouse clicks and never takes focus.

> ⚠️ **Fair play notice.** No third-party overlay can guarantee that a game will not ban you. Use it responsibly and follow the rules of the games you play.

## Screenshots

| Profile gallery | Hotkeys | Cursors |
|:---:|:---:|:---:|
| ![Profile gallery with game sections](docs/screenshots/gallery.png) | ![Hotkeys page](docs/screenshots/hotkeys.png) | ![Cursors section](docs/screenshots/cursors.png) |
| Main window: 60 presets, game sections, search and profile switcher | Global hotkeys, key bindings, how it works and safety notes | System cursors in one click: three packs, every cursor previewed |

## Features

- **Safe external overlay** — a separate layered topmost window (`WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE`), click-through, never steals focus or the cursor, per-monitor DPI aware.
- **Profile library** — 60 built-in presets split into three game sections:
  - **Rust** — 34
  - **Fortnite** — 10
  - **Misc (Разное)** — 16
  - **30 Rust reference presets** recreated as closely as possible from the provided reference screenshot: 21 use the **Pixel art** style (a pixel matrix stored inside the profile, rendered with crisp squares, 1:1 at 100%) and 9 are **Image** presets (embedded PNGs). The reference screenshot's bottom row had cropped captions, so those presets have descriptive Russian names; the duplicate "Kickz" card is named "Kickz 2" to keep names unique.
  - 21 "trending"-style presets, 3 streamer-inspired profiles and 6 base profiles.
- **Russian and English interface** — switch the language in **Settings → Interface language**; it applies instantly with no restart and is stored in `settings.json` (`Language`: `ru` / `en`). Every screen, dialog, tray item, hint, style name and section name is translated, and built-in presets with descriptive Russian names are shown in English in the English UI (the profile data itself is not renamed).
- **Game sections, search and author badges** — filter chips with live counts (All / Rust / Fortnite / Other; empty sections are hidden), search within the active section by name, style, game or author, an "inspired by" label on cards and an author badge rendered on previews.
- **System cursors in one click** — a separate **Cursors** section (marked with a “New” badge in the sidebar until first opened) with three cursor packs from the provided archives: **OutLier Lightsout v2**, **OutLier** and **Modest Dark**. Each card previews every cursor in the pack (17 icons). Clicking a card applies the whole pack to Windows at once (all 17 cursor roles, including animated busy/working cursors); the choice stays until you pick another pack or press **Reset cursor** (returns the standard Windows Aero cursors). Cursor files are unpacked from an embedded archive to `%LOCALAPPDATA%\LiteCross\cursors`.
- **Editor** — 13 crosshair styles (including image and pixel art), game section, main color, extra color (dot / core / disc cross), outline color and thickness, thickness, length, gap, dot size, opacity, monitor selection and X/Y offset from the center. Everything applies instantly and is saved automatically. Changing the game section immediately moves the card to the right gallery section.
- **Global hotkeys** — work while the app is minimized in the tray, including in-game: `F8` toggles the overlay, `F9` switches to the next profile. Both keys are rebindable to any `F1`–`F12` on the Hotkeys page.
- **Tray integration** — closing the window minimizes LiteCross to the tray by default while the crosshair keeps working. Exit from the tray menu or from Settings → Exit application.
- **Profiles management** — create, duplicate, rename and delete profiles. A new profile inherits the current game section and starts as a neat white cross; image or pixel-art content is never copied, so the result can always be tuned with the sliders.
- **Robust settings** — settings are saved atomically to JSON, a corrupt file is moved aside as a backup instead of being overwritten silently, and unexpected errors are written to a local log.

## System requirements

- **OS:** Windows 10 or Windows 11, x64.
- **Light build (recommended):** .NET Framework 4.7.1 or newer, already included in Windows 10/11. Only two files: `LiteCross.exe` and `LiteCross.exe.config` (~2 MB total, including the embedded cursor packs).
- **Self-contained build:** no runtime needed, a single ~68 MB `LiteCross.exe` with .NET 8 bundled.
- **In-game:** use **borderless / windowed fullscreen**. Exclusive fullscreen mode is rendered by the game directly and hides any overlay.

## Installation (end users)

Published builds are attached to [GitHub Releases](../../releases/latest):

| Asset | What it is |
|---|---|
| `LiteCross-portable.zip` | Light .NET Framework 4.7.1 build: `LiteCross.exe`, `LiteCross.exe.config`, short `README.txt` |
| `LiteCross-net8-win-x64.zip` | Self-contained .NET 8 build: a single `LiteCross.exe` |
| `SHA256SUMS.txt` | SHA-256 checksums of the release archives |

1. Download and extract the archive into any folder. **Keep `LiteCross.exe` and `LiteCross.exe.config` together** in the light build.
2. Run `LiteCross.exe`. The crosshair appears at the center of the primary monitor and a tray icon appears near the clock.
3. If Windows SmartScreen warns about an unsigned app, choose **More info → Run anyway**.
4. For quick access, create a desktop shortcut to `LiteCross.exe`.

The app opens its settings window on first launch. After that, closing the window sends LiteCross to the tray; double-click the tray icon to bring it back.

## Controls and hotkeys

| Action | Default | Notes |
|---|---|---|
| Toggle overlay on / off | `F8` | Global hotkey; rebindable to `F1`–`F12` |
| Switch to the next profile | `F9` | Global hotkey; cycles through all profiles; rebindable |
| Restore the window from tray | Double-click tray icon | Or right-click → **Открыть настройки** |
| Exit the app | Tray menu → **Выход** | Or **Настройки → Выход из приложения** |

Hotkeys are global and may conflict with another app or the game. If a key cannot be registered, the Hotkeys page shows which key is busy.

## Settings, data and logs

| Item | Location |
|---|---|
| Settings (both builds share the format) | `%APPDATA%\LiteCross\settings.json` |
| Backup of a corrupt settings file | `%APPDATA%\LiteCross\settings.corrupt-<yyyyMMdd-HHmmss>.json` |
| Error log | `%LOCALAPPDATA%\LiteCross\logs\error.log` (rotated to `error.log.old` at 512 KB) |

- Settings are saved automatically with a short debounce (~0.5 s) and written atomically through a temporary file.
- If `settings.json` is unreadable or corrupted, LiteCross moves it aside, loads default presets and shows a one-time warning. If saving fails, the app shows a warning once per failure streak and keeps changes in memory until exit.
- No telemetry, no network access at runtime. The error log stays on the local machine.

## Build from source

Requirements: Windows 10/11 x64 and the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```bat
build.bat
```

The script builds both editions and creates the portable archive:

- `dist\LiteCross.exe` + `dist\LiteCross.exe.config` — light .NET Framework 4.7.1 build
- `dist\LiteCross-portable.zip` — portable archive (exe + config + `README.txt`)
- `dist-net8\LiteCross.exe` — self-contained .NET 8 single-file build

Manual commands:

```bat
dotnet build -c Release
dotnet build netfx\LiteCross.NetFx.csproj -c Release
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o dist-net8
```

For development: `dotnet run -c Release`.

Notes:

- There are **no runtime NuGet dependencies**. The netfx project references `Microsoft.NETFramework.ReferenceAssemblies` (build-only, `PrivateAssets="all"`) so it compiles on machines and CI runners without the .NET Framework 4.7.1 targeting pack.
- The assembly version can be overridden at build time with `-p:Version=1.2.3`; the version shown in the UI is read from the assembly metadata.
- The .NET 8 project compiles the shared `*.cs` files and embeds `Images\*.png` and `Cursors\LiteCrossCursors.zip`; the netfx project links the same files from the repository root.

## Continuous integration and releases

The [`.github/workflows/release.yml`](.github/workflows/release.yml) workflow runs on every pushed tag matching `v*`:

1. Checks out the tag and installs .NET 8 on `windows-latest`.
2. Derives the version from the tag (for example `v1.2.0` → `1.2.0`) and passes it to both builds as `-p:Version=...`.
3. Builds the light netfx build, publishes the self-contained .NET 8 build, and packs `LiteCross-portable.zip` and `LiteCross-net8-win-x64.zip`.
4. Generates `SHA256SUMS.txt` and creates a GitHub Release with auto-generated notes via the preinstalled `gh` CLI.

To publish a release:

```bat
git tag v1.0.0
git push origin v1.0.0
```

If the workflow fails to create a release, enable **Settings → Actions → General → Workflow permissions → Read and write permissions** for the repository. Build artifacts are never committed — they exist only as release assets.

## Project structure

| Path | Purpose |
|---|---|
| `LiteCross.csproj` | .NET 8 WinForms project (`net8.0-windows`) |
| `netfx\LiteCross.NetFx.csproj` | Lightweight .NET Framework 4.7.1 project |
| `Program.cs` | Entry point, single-instance mutex, global exception handlers |
| `MainForm.cs` | Main window, top bar, tray, hotkeys, auto-save |
| `GalleryPage.cs`, `EditorPage.cs`, `HotkeysPage.cs`, `CursorsPage.cs`, `SettingsPage.cs` | Application pages |
| `OverlayForm.cs` | Click-through layered overlay window (`UpdateLayeredWindow`) |
| `CrosshairRenderer.cs` | Rendering of all crosshair styles, pixel art and images |
| `Models.cs`, `RustPresets.cs` | Profile model, game catalog, built-in presets |
| `Cursors.cs` | Cursor schemes catalog, extraction and applying system cursors |
| `SettingsStore.cs` | JSON load/save, migrations, corrupt-file quarantine, atomic write |
| `Loc.cs` | UI localization (Russian/English) and English names for built-in presets |
| `Diagnostics.cs` | Assembly version info and local error logging |
| `Controls.cs`, `Controls2.cs`, `DarkComboBox.cs`, `Theme.cs` | Custom dark UI controls and theme |
| `Native.cs`, `Compat.cs`, `CompatAttributes.cs` | Win32 interop and .NET Framework compatibility shims |
| `Images\*.png` | Embedded image presets |
| `Cursors\LiteCrossCursors.zip` | Embedded cursor pack (OutLier Lightsout v2, OutLier, Modest Dark) |
| `packaging\README.txt` | Short usage guide bundled into the portable zip |
| `build.bat` | Local build of both editions and the portable archive |
| `.github\workflows\release.yml` | Tag-triggered release pipeline |
| `docs\screenshots\` | README screenshots (`gallery.png`, `hotkeys.png`, `cursors.png`) |
| `README.ru.md` | Russian documentation |

## Security and privacy

- No hardcoded API keys, tokens, passwords or local user paths in source code. User-specific folders are resolved at runtime (`%APPDATA%`, `%LOCALAPPDATA%`).
- No network calls and no telemetry in the application.
- `.gitignore` keeps build outputs (`bin/`, `obj/`, `dist/`, `dist-net8/`), archives, logs, local settings, secrets, and personal reference screenshots out of the repository.
- Report a security issue privately to the repository owner rather than opening a public issue.

## Technical details and limitations

- Overlay: layered window updated with per-pixel alpha via `UpdateLayeredWindow`; GDI handles are released in `finally`, failures are logged.
- DPI: Per-Monitor V2; the overlay scales to the DPI of the selected monitor.
- Crosshair lines use flat (non-rounded) caps; gallery previews are shown at real size where they fit (images and pixel art 1:1), and the editor applies a slight zoom.
- Pixel-art presets store their matrix in `PixelData` (`/` separates rows, spaces separate cells, `RRGGBB` is a color, `-` is transparent).
- Exclusive fullscreen games hide every overlay; use borderless/windowed fullscreen.
- The executables are not code-signed, so SmartScreen may warn on first launch.
- Global hotkeys can be blocked by other software that already owns the same key.

## Disclaimer and third-party assets

LiteCross is an independent project and is **not affiliated with, endorsed by, or sponsored by** Crosshair X, Facepunch Studios (Rust), Epic Games (Fortnite), Roblox Corporation, Rob Run, or any streamer mentioned in preset names. Game titles and streamer names are used only to describe the presets.

- Some streamer profiles are **inspired by** publicly available crosshair descriptions (for example, Steam Workshop pages). The author's exact configuration is not public; numeric parameters are approximations, not official settings.
- Some embedded image presets (and the 30 Rust reference presets) were recreated from the user's reference screenshots. The MIT license covers the source code; third-party names, trademarks and imagery remain the property of their respective owners. **Make sure you have the right to redistribute these assets before publishing a release that includes them**; the original reference screenshots are not part of the repository.
- The built-in cursor packs (OutLier Lightsout v2, OutLier, Modest Dark) come from VSTHEMES.ORG and belong to their respective authors; they are bundled for convenience and can be replaced or removed.

## License

Source code is released under the [MIT License](LICENSE). Copyright (c) 2026 gikul.
