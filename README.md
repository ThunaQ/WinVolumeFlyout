# WinVolumeFlyout

[![GitHub Release](https://img.shields.io/github/v/release/ThunaQ/WinVolumeFlyout?style=for-the-badge&logo=github&color=60CDFF)](https://github.com/ThunaQ/WinVolumeFlyout/releases/latest)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Platform](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6?style=for-the-badge&logo=windows&logoColor=white)](https://www.microsoft.com/windows)

A lightweight, modern Windows 11 volume mixer and system-wide media control flyout built with **C# / WPF**. It replaces the limited default Windows 11 volume bar with a per-application audio mixer, live peak meters, instant output device switching, and media playback controls.

![WinVolumeFlyout Preview](WinVolumeFlyout/assets/preview.png)

## Installation

Download the latest release from the **[Releases](https://github.com/ThunaQ/WinVolumeFlyout/releases/latest)** page:

- **`WinVolumeFlyout-v1.0.0-Setup.exe`** — Standard Windows installer with Start Menu shortcuts and optional auto-startup integration.
- **`WinVolumeFlyout-v1.0.0-Portable.exe`** — Standalone single-file executable (no installation required).

## Features

- **Per-Application Volume Control (WASAPI):** Adjust volume levels and mute individual running applications independently with real-time peak audio meters.
- **System-Wide Media Controls (SMTC):** View currently playing track title, artist, and album artwork from Spotify, browsers, or media players, with Play/Pause and Next/Previous controls.
- **Instant Output Device Switcher:** Switch seamlessly between headphones, speakers, and monitors directly from the flyout header.
- **Default Win11 OSD Suppression:** Intercepts hardware volume keys (`Volume Up`, `Volume Down`, `Mute`) via a low-level keyboard hook (`WH_KEYBOARD_LL`) so the native Windows 11 volume bar never overlaps the flyout.
- **Focused App Quick-Control:** Adjust or mute only the currently active foreground window without opening the mixer.
- **Fullscreen Game Safe:** Automatically suppresses the visual flyout during exclusive fullscreen games (`SHQueryUserNotificationState`) while keeping background audio hotkeys active.
- **Collapsible & Lightweight:** Collapse the per-app mixer list into a compact view, control any slider via mouse wheel scroll, and run at `0%` idle CPU usage from the system tray.

## Keyboard & Mouse Shortcuts

| Input | Action |
| :--- | :--- |
| `Volume Up` / `Volume Down` | Adjust Master Volume (`±2%`) and show flyout |
| `Volume Mute` | Toggle Master Mute |
| `Alt` + `Volume Up` / `Volume Down` | Adjust currently focused window's volume (`±4%`) |
| `Alt` + `Volume Mute` | Mute/Unmute currently focused window |
| `Mouse Wheel` (over any slider) | Fine-tune volume (`±4%`) |

## Tech Stack & Architecture

- **Framework:** .NET 10 / C# (WPF)
- **Audio Engine:** Windows Core Audio API (WASAPI) via `NAudio` & COM `IPolicyConfig`
- **Media Integration:** Windows Runtime `GlobalSystemMediaTransportControlsSessionManager` (SMTC)
- **System Hooks & Interop:** Win32 `user32.dll` (`WH_KEYBOARD_LL`, `WS_EX_NOACTIVATE`) & `shell32.dll`

## Building from Source

1. Clone the repository:
   ```bash
   git clone [https://github.com/ThunaQ/WinVolumeFlyout.git](https://github.com/ThunaQ/WinVolumeFlyout.git)
   ```
2. Open `WinVolumeFlyout.slnx` in Visual Studio 2022 / 2026 (with **.NET desktop development** workload).
3. Restore NuGet packages (`NAudio`) and press **F5** to build and run.

## Roadmap

- [x] Per-app volume mixer & live peak meters
- [x] SMTC media card with album art & playback controls
- [x] Audio output device switcher
- [x] System tray icon & Windows startup toggle
- [x] Single-instance lock (`Mutex`) to prevent duplicate background processes
- [x] Active window quick-mute / volume hotkey (`Alt + Volume Keys`)
- [x] Exclusive fullscreen game protection & collapsible mixer layout
- [x] Standalone portable & installer release (`v1.0.0`)