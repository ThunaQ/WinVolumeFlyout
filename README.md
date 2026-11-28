# WinVolumeFlyout

A lightweight, modern Windows 11 volume mixer and media control flyout built with **C# / WPF**. It replaces the limited default Windows 11 volume bar with a fast, per-application audio mixer, live peak meters, output device switcher, and system-wide media controls.

![WinVolumeFlyout Preview](WinVolumeFlyout/assets/preview.png)

## Features

- **Per-Application Volume Control (WASAPI):** Adjust volume levels and mute individual running applications independently with real-time peak audio meters.
- **System-Wide Media Controls (SMTC):** View currently playing track title, artist, and album artwork from Spotify, browsers (YouTube), or media players, with Play/Pause and Next/Previous controls.
- **Instant Output Device Switcher:** Switch seamlessly between headphones, speakers, and monitors directly from the flyout header.
- **Default Win11 OSD Suppression:** Intercepts hardware volume keys (`Volume Up`, `Volume Down`, `Mute`) via a low-level keyboard hook (`WH_KEYBOARD_LL`) so the native Windows 11 volume bar never overlaps the flyout.
- **Precision Scroll Control:** Hover over any slider and use the mouse wheel for fine-grained volume adjustments.
- **Minimal Resource Footprint:** Event-driven architecture (`0%` idle CPU usage) with a dark-themed system tray icon and optional Windows startup integration.

## Tech Stack & Architecture

- **Framework:** .NET 10 / C# (WPF)
- **Audio Engine:** Windows Core Audio API (WASAPI) via `NAudio` & COM `IPolicyConfig`
- **Media Integration:** Windows Runtime `GlobalSystemMediaTransportControlsSessionManager` (SMTC)
- **System Hooks:** Win32 `user32.dll` (`SetWindowsHookEx` / `WH_KEYBOARD_LL`)

## Getting Started

### Prerequisites
- Windows 10 (build 19041+) or Windows 11
- [.NET 10 SDK](https://dotnet.microsoft.com/)
- Visual Studio 2022 / 2026 (with **.NET desktop development** workload)

### Build & Run
1. Clone the repository:
   ```bash
   git clone [https://github.com/ThunaQ/WinVolumeFlyout.git](https://github.com/ThunaQ/WinVolumeFlyout.git)
   ```
2. Open `WinVolumeFlyout.sln` in Visual Studio.
3. Restore NuGet packages (`NAudio`) and press **F5** to build and run.

## Roadmap

- [x] Per-app volume mixer & live peak meters
- [x] SMTC media card with album art & playback controls
- [x] Audio output device switcher
- [x] System tray icon & startup toggle
- [ ] Single-instance lock (`Mutex`) to prevent duplicate background processes
- [ ] Active window quick-mute / scroll hotkey
- [ ] Standalone installer release (`v1.0`)