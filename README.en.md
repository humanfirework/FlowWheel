<div align="center">
  <img src="Assets/icons/flowwheel-app.png" width="120" alt="FlowWheel icon" />
</div>

<h1 align="center">FlowWheel</h1>

<div align="center">

[![License](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![Build Status](https://github.com/humanfirework/FlowWheel/actions/workflows/build.yml/badge.svg)](https://github.com/humanfirework/FlowWheel/actions)
[![Version](https://img.shields.io/badge/version-v1.8.2-green.svg)](https://github.com/humanfirework/FlowWheel/releases)

[中文](./README.md) | **English**

</div>

## Overview

FlowWheel is a Windows auto-scrolling tool: press the middle mouse button (or another trigger you choose) to set an anchor, then move the pointer to scroll by direction and distance. Release or trigger again to glide with inertia. The default UI uses warm paper, ink teal and small orange accents; the settings and update windows use native Fluent window chrome.

## Interface previews

![Settings window in English, light theme](docs/previews/settings-en.png)

| Dark theme | Update dialog |
| --- | --- |
| ![Settings window, dark theme](docs/previews/settings-dark.png) | ![Update dialog](docs/previews/update-dialog-light.png) |

These are screenshots of the running windows ([English About page](docs/previews/about-en.png)). The default paper-wing sprite blinks, flaps, looks toward the pointer, tilts with the drag and smiles on release:

![Paper-wing sprite motion preview](docs/previews/flowwheel-motion.gif)

[Static preview of the animation states](docs/previews/flowwheel-overlay-states.png)

## Core features

### Scrolling modes

- **Click to toggle (default)**: one press of the trigger places the anchor; move the pointer without holding a button to scroll. Pressing the trigger again releases the drag into inertia; left/right or another mouse button stops immediately.
- **Hold and drag**: hold the trigger while dragging. Releasing throws the scroll with inertia. With modifier combinations, the modifier and main key can be released in either order.
- **Continuous directions**: drag up, down, left, right or diagonally. Pointer displacement is converted to a continuous vector, so all eight major directions are natural parts of it. Vertical and horizontal sensitivity are independent; axis lock is adjustable.
- **Inertia physics**: release velocity sets the initial fling speed. Fine controls include friction, inertia multiplier, response time, soft start and maximum speed.
- **Accidental-scroll protection**: adjustable dead zone and delayed start for hold mode. A delayed middle-button press is kept separate from an ordinary middle click.

### Wheel and reading

- **Smooth wheel (optional)**: turns discrete wheel notches into an eased animation, with 60–300 ms duration. It works while idle; Ctrl/Shift/Alt/Win combinations, filtered apps and already-active scroll sessions pass through natively.
- **Reading mode (optional)**: enable it in settings, then press its hotkey (default `Ctrl+Alt+R`) to start or stop continuous scrolling. The wheel adjusts speed in real time; the initial speed never exceeds the configured maximum.
- **Global enable**: customise the global toggle hotkey (default `Ctrl+Alt+S`); the master switch is also available in settings and the tray.

### Triggers and hotkeys

- **Mouse triggers**: `MiddleMouse`, `XButton1`, `XButton2`, with Ctrl/Alt/Shift/Win combinations. Global toggle and Reading mode hotkeys can also record these mouse buttons via “Listen”.
- **Keyboard triggers**: letters, digits, Space, Enter, Tab, arrow keys, numpad and punctuation keys, plus F1–F24. Press a key while “Listen” is active, or type its name manually.
- **Shared key parsing**: number keys accept both `D0…D9` and `0…9`; global hotkeys and scroll triggers use the same key catalog. Conflicting shortcuts are flagged in settings.

### Apps and windows

- **Blacklist / whitelist**: block auto-scroll in games and other selected apps, or enable it only for apps on the allow list.
- **Per-app parameters**: turn on “Use custom settings” for an app to give it its own sensitivity and dead zone. In blacklist mode this switch also makes the app an allowed exception.
- **Synchronised scrolling (experimental)**: discover other monitors and adjacent visible windows, then post matching wheel messages while dragging. This is a best-effort helper; not every app accepts posted wheel messages.
- **Smart filtering**: pauses while FlowWheel's own window is active, with optional warnings when the target has higher privileges.

### Appearance and feedback

- **Fluent chrome**: settings and update windows use [WPF-UI](https://github.com/lepoco/wpfui) 4.3.0 `FluentWindow` / `TitleBar`, with Mica backdrop, rounded corners and theme-aware captions. The startup splash remains a short borderless progress card.
- **Light, dark and follow-system themes**: warm paper light palette and ink-dark palette. The sidebar shares one selection bar that glides and settles between pages.
- **Paper-wing sprite**: an original vector sprite whose eyes and tilt follow the drag direction; wings flap and a release ripple adds feedback. You can replace its appearance with a custom PNG/JPG icon.
- **Responsive layout**: minimum width 520, adaptive page headlines, and saved window position and size.

## Quick start

### Install

```powershell
# Scoop (recommended)
scoop install https://github.com/humanfirework/FlowWheel/raw/main/flowwheel.json

# Update
scoop update flowwheel
```

Or download `FlowWheel.exe` from [Releases](https://github.com/humanfirework/FlowWheel/releases) and run it directly.

### Use

1. Launch FlowWheel; it lives in the system tray.
2. In a scrollable window, click the default trigger (middle mouse). Move the pointer away from the anchor to scroll; left/right click stops.
3. If you prefer holding, choose “hold and drag” under Behaviour → Trigger mode.
4. For a fling, press the trigger again in toggle mode, or simply release the held trigger.
5. For hands-free continuous reading, enable Reading mode on the Behaviour page, press `Ctrl+Alt+R` to toggle it, and use the wheel to change speed.

> Defaults: Toggle mode, middle-mouse trigger, smooth wheel off, reading mode off. All are configurable; hotkeys are grouped on the Shortcuts page.

## Configuration and privacy

- An existing writable portable `config.json` beside the executable keeps being used. Fresh installs use `%APPDATA%\FlowWheel\config.json`. Placement is saved even before the settings window is closed, and missing or invalid values from older configs are normalised on load.
- Settings stay local. There are **no accounts, behaviour telemetry or usage-data uploads**.
- The automatic update check requests public release metadata from GitHub Releases, cached for at most 24 hours after a successful check. “Update now” hands the release page to the system browser; installing is your choice.
- Global mouse/keyboard listeners operate only while FlowWheel is running, for triggers and hotkey capture. They do not record input content.

## FAQ

### My hotkey/trigger is saved but nothing happens

- Make sure the master “Enable auto-scroll” switch is on and FlowWheel is still in the tray.
- Check the black/whitelist rules for the target; in blacklist mode only entries with custom settings enabled are exceptions.
- Check shortcut conflicts. Record combinations with “Listen” instead of typing an unsupported manual name.
- Apps running as administrator can reject input from a standard-privilege process. FlowWheel warns about higher-privilege targets; elevate only when needed.

### The wheel feels sticky or delayed

- Smooth wheel is off by default. If enabled, shorten its animation duration (minimum 60 ms) on the Behaviour page.
- Holding Ctrl/Shift/Alt/Win passes the wheel through for zooming, horizontal scrolling and system combinations.

### A window does not follow synchronised scrolling

- The experimental feature probes adjacent windows and posts `WM_MOUSEWHEEL` / `WM_MOUSEHWHEEL`. Some games, sandboxes and apps that ignore posted wheel messages will not respond.
- Check permission compatibility with elevated targets and that the window is not filtered out.

## Architecture

```text
UI (WPF .NET 10, WPF-UI Fluent chrome)
 ├─ SettingsWindow / UpdateWindow / SplashWindow / OverlayWindow
 ├─ Themes: paper-light / ink-dark palettes, shared indicator animation
 └─ Controls: curve editor, toggle switch
Core
 ├─ AutoScrollManager: trigger state machine, smooth-wheel, reading-mode gates
 ├─ ScrollEngine: directional velocity, inertia loop, SendInput wheel output
 ├─ SyncScrollManager: adjacent-window probing + posted wheel messages
 ├─ WindowManager: foreground process detection + rules/profiles
 ├─ AccelerationCurve / DirectionVector: pure math helpers
 └─ ConfigManager / ThemeManager / LanguageManager / UpdateManager
Platform
 └─ MouseHook / KeyboardHook / NativeMethods / PrivilegeHelper
```

Design notes: [UI and motion design](docs/DESIGN.md), [BetterGI source review](docs/BETTERGI-REFERENCE.md), [change and verification log](docs/CHANGELOG-UI.md), [performance baseline](docs/PERFORMANCE.md). WPF-UI and other notices are in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

## System requirements

- Windows 10/11 (64-bit). The actual UI validation environment is **Windows 11 25H2, .NET 10, 125% scaling**; Windows 10 is not yet tested here.
- The .NET 10 SDK is required to build from source; use a published release for the self-contained single-file build.
- Any resolution with high-DPI support. Mica requires a supporting Windows 11 build and may fall back to a plain backdrop on older systems.

## Contributing

```powershell
git clone https://github.com/humanfirework/FlowWheel.git
cd FlowWheel

# Restore NuGet dependencies such as WPF-UI and WebView2, then build
dotnet build FlowWheel.csproj -c Debug

# Run in development mode
dotnet run --project FlowWheel.csproj -c Debug

# Regression checks (config, key names, direction vector, curves)
dotnet run --project tests/FlowWheel.Checks/FlowWheel.Checks.csproj -c Debug
```

Issues and pull requests are welcome. When changing core input handling, themes or config formats, please also add the checks and any unverified points to `docs/CHANGELOG-UI.md`.

## Support

If FlowWheel helps you, consider buying me a coffee. Thank you!

<div align="center">
  <table>
    <tr>
      <td align="center">
        <img src="https://github.com/humanfirework/FlowWheel/raw/main/Assets/alipay_qr.jpg" width="150" alt="Alipay" />
        <br/>
        <strong>Alipay</strong>
      </td>
      <td width="40"></td>
      <td align="center">
        <img src="https://github.com/humanfirework/FlowWheel/raw/main/Assets/weixin.jpg" width="150" alt="WeChat Pay" />
        <br/>
        <strong>WeChat Pay</strong>
      </td>
    </tr>
  </table>
</div>

## License

[MIT License](LICENSE). Third-party libraries and reference projects are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
