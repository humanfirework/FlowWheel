<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="Assets_for_GitHub_Readme/banner-dark.png">
    <source media="(prefers-color-scheme: light)" srcset="Assets_for_GitHub_Readme/banner-light.png">
    <img src="Assets_for_GitHub_Readme/banner-light.png" alt="FlowWheel — smooth auto-scroll for Windows" width="100%">
  </picture>
</p>

<p align="center">
  <a href="https://github.com/humanfirework/FlowWheel/releases/latest"><img src="https://img.shields.io/github/v/release/humanfirework/FlowWheel?sort=semver&label=release" alt="Latest release"></a>
  <a href="https://github.com/humanfirework/FlowWheel/actions/workflows/build.yml"><img src="https://github.com/humanfirework/FlowWheel/actions/workflows/build.yml/badge.svg" alt="Build status"></a>
  <a href="https://github.com/humanfirework/FlowWheel/releases"><img src="https://img.shields.io/github/downloads/humanfirework/FlowWheel/total?label=downloads" alt="Downloads"></a>
  <img src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011%20x64-0078D4?logo=windows11&logoColor=white" alt="Windows 10/11 x64">
  <img src="https://img.shields.io/badge/C%23-WPF-239120?logo=csharp&logoColor=white" alt="C# / WPF">
  <img src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white" alt=".NET 10">
  <a href="LICENSE"><img src="https://img.shields.io/github/license/humanfirework/FlowWheel?color=blue" alt="MIT License"></a>
</p>

<p align="center">
  <a href="./README.md">中文</a> | <strong>English</strong> · <a href="#quick-start">Quick start</a> · <a href="#screenshots">Screenshots</a> · <a href="#faq">FAQ</a>
</p>

> **Press the middle button, drag to scroll, release to glide.**  
> FlowWheel is a native Windows auto-scroll utility: no browser extension, no per-app integration, and a smooth browser-style scrolling experience in any scrollable window.

## Why FlowWheel

| Feature | What it does |
| --- | --- |
| **Middle-click to start** | Press the middle mouse button (or a custom XButton / keyboard key) to place an anchor, then move the pointer to control direction and speed. Press again or release to fling into inertia. |
| **Real smooth inertia** | Displacement drives continuous velocity; release speed is measured from recent pointer samples. Tune friction, response time, soft start, axis lock and max speed; choose linear, exponential, logarithmic, sigmoid or a custom curve. |
| **Smooth wheel & reading mode** | Turn notches into eased animations, or enable Reading mode (`Ctrl+Alt+R` by default) for hands-free scrolling with live wheel speed control. |
| **Per-app control** | Blacklist / whitelist rules, per-app sensitivity and dead zone, per-app Smooth Wheel opt-out, multi-monitor sync (experimental), and clear warnings for elevated targets. |
| **Native Fluent UI** | Built with C# / WPF / .NET 10 and [WPF-UI](https://github.com/lepoco/wpfui): Mica backdrop, light / dark / follow-system themes, FlowWheel Flyer vector mark, custom icon set, and full Chinese / English UI. |
| **Lightweight while idle** | The tray-only path does not pre-create the full-screen overlay or load WPF-UI Fluent dictionaries. Releases ship both a **standard small build** and a **low-memory build** (~200MB idle RAM). |
| **Local, private, open** | Settings stay on your PC — no account, telemetry or usage uploads. MIT licensed, with 36 regression check groups and dual-build automated releases. |

## Screenshots

<a id="screenshots"></a>

| Light theme | Dark theme |
| --- | --- |
| ![Settings window — light theme](docs/previews/readme-general-light.png) | ![Settings window — dark theme](docs/previews/readme-general-dark.png) |

<p align="center">
  <img src="docs/previews/icon-sizes-round9.png" alt="FlowWheel Flyer icon at multiple sizes" width="92%">
</p>

| Configuration & diagnostics | About |
| --- | --- |
| ![Configuration and diagnostics](docs/previews/round9-configdiag.png) | ![About FlowWheel](docs/previews/round9-about.png) |

<p align="center">
  <img src="docs/previews/overlay-spring-8way.png" alt="Overlay mascot on light and dark backgrounds" width="430">
</p>

All screenshots are from the running v1.9.1 Windows client at 125% scaling. The vector overlay mascot looks toward the drag direction, tilts, flaps its wings and lights up gem arrows; you can also replace it with your own PNG / JPG icon.

## Core features

### Triggers and scroll engine

- **Click to toggle (default)**: press the trigger once to set an anchor and move the pointer without holding anything; press again to release inertia, or press left / right click or `Esc` to stop immediately.
- **Hold and drag**: hold the trigger while dragging; release to continue with the measured flick velocity. Turn on “Stop on release” below it to stop immediately when the trigger is released instead (press, move, release — done). Modifiers and the main key can be released in either order.
- **8 directions with continuous input**: up, down, left, right and diagonals all work naturally. Optional axis lock, independent vertical / horizontal sensitivity and dead zones.
- **Fine-tuning**: four one-click feel presets (Gentle / Balanced / Swift / Precise); independent vertical / horizontal sensitivity and dead zones, soft-start range, response time, axis lock ratio, friction, inertia multiplier and maximum speed; optional per-axis drag direction inversion; optional “break speed limit”.
- **Smoother custom curves**: custom curves use shape-preserving monotone cubic interpolation (PCHIP), so passing through multiple control points creates no flat spots or kinks. The editor includes Soft S / Fast start / Fine control templates, a live “drag → speed output” readout, right-click add/remove and live drag preview.
- **Accidental-scroll protection**: delayed start (off by default); a delayed middle click is kept separate from an ordinary click.

### Smooth wheel and reading mode

- **Smooth wheel**: converts wheel notches into a 60–300 ms eased animation; off by default. Ctrl / Shift / Alt / Win combinations pass through untouched for zooming and native shortcuts.
- **Reading mode**: toggle continuous scrolling with its hotkey (default `Ctrl+Alt+R`), and adjust speed live with the wheel (5–100 px/s per notch, configurable); initial speed never exceeds the configured maximum.
- **Global switch**: press `Ctrl+Alt+S` (default) to pause / resume auto-scroll globally, or use the settings / tray switch; the tray menu also has a quick Smooth Wheel toggle and Feel Presets submenu (Gentle / Balanced / Swift / Precise).

### Triggers, hotkeys and app filtering

- **Mouse triggers**: `MiddleMouse`, `XButton1`, `XButton2`, with Ctrl / Alt / Shift / Win modifiers; global hotkeys can also record mouse buttons.
- **Keyboard triggers**: letters, digits, Space, Enter, Tab, arrow keys, numpad, punctuation and F1–F24 — record via “Listen” or type a key name.
- **App filtering**: blacklist / whitelist; enable “Use custom settings” per app for its own sensitivity and dead zone, and optionally disable Smooth Wheel for that app only; FlowWheel's own window is never treated as a target.
- **Fullscreen auto-pause**: optional — while a foreground window covers its whole monitor (games, fullscreen video, presentations), triggers and smooth wheel are ignored to prevent accidental input.
- **Synchronised scrolling (experimental)**: posts matching wheel messages to other monitors or adjacent visible windows; support depends on the target app.
- **Elevated target prompt**: warns when the target window runs as administrator while FlowWheel is not elevated, and offers a one-click elevated restart.

### Appearance, overlay and diagnostics

- **Fluent windows**: [WPF-UI](https://github.com/lepoco/wpfui) 4.3.0 `FluentWindow` / `TitleBar`, Mica backdrop, rounded corners, theme-aware caption and custom bold-stroke icon set.
- **Light / dark / follow system**: two complete palettes; grouped indented sidebar with a shared sliding indicator and visible keyboard focus states. Pages transition with a single-page slide + fade so the scrollbar never jumps between two laid-out pages, and rapid navigation can interrupt the previous animation.
- **Brand and splash**: one vector source (`Core/BrandIconArt.cs`) drives the "FlowWheel Flyer" mark (warm cream tile, mint round spirit, bold ink outline, wing-ears and a curling ribbon) shared with the overlay character, plus a 10-frame multi-size `app.ico` whose small sizes thicken the eyes and drop fine details; the startup splash uses a restrained brand animation with scroll-cue chevrons.
- **Lightweight while idle**: the tray-only path does not create the full-screen transparent overlay or load WPF-UI's Fluent dictionaries. Both are created on demand — on first scroll, or when Settings / Update first opens — cutting idle memory substantially.
- **Overlay mascot**: original vector sprite with 8-way gem compass, spring push / overshoot, reading / drag / release expressions and a state badge; custom PNG / JPG icon supported.
- **Configuration & diagnostics**: export / import JSON config (with automatic `config.json.bak`), open config folder, inspect hooks / elevation / performance mode, copy diagnostics, and reset everything to defaults. The update dialog uses a launcher-style illustration layout and native FlowDocument release notes with no WebView2 dependency.
- **In-app updates**: when a new release is found you can pick “Start update”, “Remind me later” or “Skip this version”. Starting the update downloads the package inside the update window with live progress and speed, verifies its SHA-256 digest, extracts it and automatically restarts FlowWheel to replace `FlowWheel.exe` and `app.ico` — no browser detour. Failures can be retried or fall back to the release page; skipping ignores that release until a newer one appears.

## Quick start

<a id="quick-start"></a>

### Requirements

- Windows 10 / 11 (64-bit)
- Release builds are self-contained single-file executables — no .NET runtime installation needed
- Mica backdrop requires Windows 11 22H2 or newer; older systems fall back to an opaque background
- Full UI validation environment: Windows 11 25H2 at 125% scaling; Windows 10 has not been fully tested yet

### Install

**Option 1: Scoop (recommended)**

```powershell
scoop install https://github.com/humanfirework/FlowWheel/raw/main/flowwheel.json
# Update later
scoop update flowwheel
```

**Option 2: Direct download**

1. Pick a build on [Releases](https://github.com/humanfirework/FlowWheel/releases/latest):
   - `FlowWheel-Windows-x64.zip` — **standard small build**, ~85MB extracted, ~300MB idle RAM (Scoop default)
   - `FlowWheel-Windows-x64-low-memory.zip` — **low-memory build**, ~201MB extracted, ~196–206MB idle RAM
2. Extract and keep `FlowWheel.exe` and `app.ico` together in one folder (`app.ico` is used for crisp tray / taskbar icons)
3. Run `FlowWheel.exe`; it lives in the system tray. Both builds are identical in features — only single-file compression differs.

### 30-second tour

1. Launch FlowWheel — it runs in the system tray; right-click the tray icon to open settings.
2. In any scrollable window, press the **middle mouse button**, then move the pointer up / down / left / right to scroll.
3. Press the middle button again to release the current drag into inertia; left or right click stops immediately.
4. Prefer holding? Switch to “Hold and drag” under **Settings → Trigger & wheel → Trigger mode**; enable “Stop on release” below it to stop the moment you let go.
5. For hands-free reading, enable Reading mode on the Behavior page, press `Ctrl+Alt+R`, and adjust speed with the wheel.

| Action | Default |
| --- | --- |
| Trigger key | Middle mouse `MiddleMouse` |
| Trigger mode | Click to toggle (Toggle) |
| Global pause / resume | `Ctrl+Alt+S` |
| Reading mode toggle | `Ctrl+Alt+R` |
| Smooth wheel | Off |
| Theme | Light (dark / follow system available) |

> Every binding is configurable in Settings; the Shortcuts page supports captured input and shows inline conflict warnings.

## Configuration and privacy

- If a writable portable `config.json` exists next to the executable, FlowWheel keeps using it; otherwise it uses `%APPDATA%\FlowWheel\config.json`.
- Writes are atomic (temp file + replace); unreadable configs are backed up to `config.json.bak` before any overwrite, and missing or out-of-range values are normalised on load.
- Settings stay local — **no accounts, behaviour telemetry or usage-data uploads**.
- The automatic update check only reads public GitHub Releases metadata, cached for at most 24 hours after success; the update package is downloaded from GitHub Releases only after you choose “Start update”. The download is verified against the SHA-256 digest published by GitHub before it is extracted and used to replace the program files. If the install folder is not writable or the download fails, the dialog shows the error and lets you retry or open the release page.
- Global mouse / keyboard listeners only operate while FlowWheel runs, for triggers and hotkey capture; they never record input content.

## FAQ

<a id="faq"></a>

### The trigger key does nothing

- Make sure “Enable auto-scroll” is on and the tray icon is still present.
- Check blacklist / whitelist rules for the target app; in blacklist mode only entries with “Use custom settings” enabled are exceptions.
- Check the Shortcuts page for conflicts between trigger, global toggle and Reading mode hotkeys.
- If the target window runs as administrator, a standard-privilege FlowWheel cannot inject wheel input into it; use the elevated restart prompt when needed.

### The wheel feels sticky or delayed

- Smooth wheel is off by default; if enabled, shorten its duration (minimum 60 ms) on the Trigger & wheel page.
- Holding Ctrl / Shift / Alt / Win passes wheel input through natively for zooming and horizontal scrolling.

### A window does not follow synchronised scrolling

- Synchronised scrolling is a best-effort helper based on adjacent-window probing and `WM_MOUSEWHEEL` / `WM_MOUSEHWHEEL`; some games, sandboxes or apps that ignore posted wheel messages will not respond.
- Make sure the window is not filtered out and that elevation levels are compatible (admin windows need FlowWheel elevated too).

### Configuration or window placement looks wrong

- Open **Configuration & diagnostics** to export the current config, import a backup, open the config folder, or reset everything to defaults (a `config.json.bak` is kept).
- You can also edit `%APPDATA%\FlowWheel\config.json` manually; a corrupted file is automatically backed up as `config.json.bak` and FlowWheel starts with defaults.

### Why do the splash and overlay animate?

- FlowWheel uses WPF vectors and spring animations and follows the display refresh rate on 120 / 144 Hz screens; animations degrade to static rendering when Windows animations are disabled.
- The performance mode (Power saver / Balanced / High performance) only controls FlowWheel's own scroll pump rate and overlay FPS cap — it never changes OS power plans or other applications.

## Architecture

```text
FlowWheel (C# · WPF · .NET 10)
├─ UI/                    SettingsWindow · SplashWindow · OverlayWindow · UpdateWindow
│  └─ Controls/           FlowWheelMark (vector logo) · GlyphIcon set · CurveEditor · ToggleSwitch
├─ Core/                  AutoScrollManager · ScrollEngine · SyncScrollManager
│                         ConfigManager · WindowManager · AccelerationCurve
│                         SmoothWheelDamper · PerformanceTuning · BrandIconArt
│                         UiResources (on-demand Fluent resources) · UpdateManager
│                         ThemeManager · LanguageManager · UrlHelper
├─ Platform (Core/)       MouseHook · KeyboardHook · NativeMethods · PrivilegeHelper
├─ Themes/                Light / Dark palettes and Fluent control styles
├─ Resources/Languages/   zh-CN · en-US (matching keys)
├─ tests/FlowWheel.Checks 36 headless regression check groups
└─ tools/                 Icon generation and ICO packing tools
```

- **Scroll engine**: high-resolution `Stopwatch` loop at 30 / 60 / 120 Hz; wheel input via `SendInput`; pointer displacement vector and acceleration curve produce velocity; release velocity is estimated from recent pointer samples for inertia.
- **Input hooks**: low-level mouse / keyboard hooks stay lightweight; a watchdog reinstalls hooks only after sleep / session switch or when the pointer actually moved while hooks stayed silent.
- **Config**: `System.Text.Json` with atomic writes, normalisation and backup-before-overwrite on import.
- **Release**: GitHub Actions builds two self-contained single-file win-x64 packages on `v*` tags — the compressed standard small build and the uncompressed low-memory build — creates a GitHub Release with both assets, and updates the Scoop manifest version and SHA256 for the standard build.

Design and verification notes:

- [UI and motion design](docs/DESIGN.md)
- [BetterGI source review](docs/BETTERGI-REFERENCE.md)
- [Change and verification log](docs/CHANGELOG-UI.md)
- [Performance baseline and test report](docs/TEST-REPORT-V1.8.2.md)
- [Splash redesign](docs/SPLASH-REDESIGN-V1.8.3.md)
- [v1.9.3 Beta release notes and verification](docs/RELEASE-V1.9.3-BETA.md)
- [v1.9.2 release notes and verification](docs/RELEASE-V1.9.2.md)
- [v1.9.1 release notes and verification](docs/RELEASE-V1.9.1.md)
- [v1.9.0 release notes and verification](docs/RELEASE-V1.9.0.md)
- [Icon and memory optimization notes (Round 9)](docs/PERF-ICON-ROUND9.md)
- [Third-party notices](THIRD-PARTY-NOTICES.md)

## Build from source

Requires Windows and the .NET 10 SDK:

```powershell
git clone https://github.com/humanfirework/FlowWheel.git
cd FlowWheel

# Restore dependencies and build Debug
dotnet build FlowWheel.csproj -c Debug

# Run in development mode
dotnet run --project FlowWheel.csproj -c Debug

# Run regression checks (36 groups)
dotnet run --project tests/FlowWheel.Checks/FlowWheel.Checks.csproj -c Debug

# Low-memory build: uncompressed single file (outputs to ./publish-low-memory)
dotnet publish FlowWheel.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=false -o ./publish-low-memory

# Standard small build: compressed single file (outputs to ./publish)
dotnet publish FlowWheel.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -o ./publish
```

## Contributing

Issues and pull requests are welcome — bug reports, feel suggestions, translation fixes and UI polish all help.

- For bug reports, include your Windows version, display scaling, reproduction steps and expected behaviour.
- When changing core input handling, themes or config formats, run `tests/FlowWheel.Checks` and record verified / unverified points in `docs/CHANGELOG-UI.md`.
- UI changes are easier to review with light / dark screenshots attached.

## Support

If FlowWheel helps you, consider buying me a coffee. Thank you!

<div align="center">
  <table>
    <tr>
      <td align="center">
        <img src="Assets/alipay_qr.jpg" width="150" alt="Alipay QR code" />
        <br/>
        <strong>Alipay</strong>
      </td>
      <td width="40"></td>
      <td align="center">
        <img src="Assets/weixin.jpg" width="150" alt="WeChat Pay QR code" />
        <br/>
        <strong>WeChat Pay</strong>
      </td>
    </tr>
  </table>
</div>

## License

[MIT License](LICENSE). Third-party components such as WPF-UI and Markdig are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).