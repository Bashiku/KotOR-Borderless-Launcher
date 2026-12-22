# KotOR Borderless Launcher

[![Total Downloads](https://img.shields.io/github/downloads/Bashiku/KotOR-Borderless-Launcher/total?style=for-the-badge&logo=github&color=2ea44f)](https://github.com/Bashiku/KotOR-Borderless-Launcher/releases)
[![Latest Release](https://img.shields.io/github/v/release/Bashiku/KotOR-Borderless-Launcher?style=for-the-badge&logo=github&color=0969da)](https://github.com/Bashiku/KotOR-Borderless-Launcher/releases/latest)
[![Latest Downloads](https://img.shields.io/github/downloads/Bashiku/KotOR-Borderless-Launcher/latest/total?style=for-the-badge&color=1f6feb)](https://github.com/Bashiku/KotOR-Borderless-Launcher/releases/latest)

A portable launcher for **Star Wars: Knights of the Old Republic** (2003) that runs the game in a true borderless fullscreen window at any resolution, with the widescreen fixes the game needs on modern monitors.

KotOR only supports exclusive fullscreen (display-mode switch, slow alt-tab) or a small framed window. External tools that force a window borderless tend to fight with the game. This mod fixes the problem from the inside: a small `dinput8.dll` proxy that the game loads by itself at startup, before any game code runs, hooks the window and display-mode calls the game makes. Nothing is injected and swkotor.exe is never modified on disk.

> **Release metrics note:** GitHub provides cumulative asset `download_count` values via its [Releases API](https://api.github.com/repos/Bashiku/KotOR-Borderless-Launcher/releases) and the badges above. There is no built-in daily chart or country breakdown; **Insights → Traffic** only tracks repository views and clones, not release downloads.

## Features

**Borderless window**
- True borderless fullscreen at any resolution (1080p, 1440p, 4K, ultrawide)
- No display-mode switching, not even for intro or cutscene videos
- Instant alt-tab; the window is not "always on top"
- The game no longer hides or disables the Windows taskbar while videos play
- Multi-monitor selection and optional cursor lock
- Windowed and original fullscreen modes are still available
- Graphics card selection for PCs with two GPUs (uses Windows' own per-app setting)
- NVIDIA: sets the driver's *Vulkan/OpenGL present method* for the game automatically, and restores it when turned off

**Widescreen fixes**
- Enable all resolutions (1920x1080 and above)
- Fix for the game's own crash at 1280x720, 1280x800 and other 1280-wide resolutions
- Movie resolution fix (videos at your resolution instead of 640x480)
- Subtitle position fix for cutscenes
- HUD generated for your real resolution, plus full-resolution menu and loading backgrounds
- Screen fade covers the whole screen when an area loads (the original stops at 1600 pixels)
- No restart needed: every patch is applied before the game's own code runs

**Extras**
- Skip the startup logo videos (story cutscenes are not affected)
- Disable DPI scaling for the game automatically
- Optionally block the game's desktop gamma changes
- One-click desktop shortcut that launches with saved settings
- English and Turkish UI (follows the Windows language, switchable)

## Compatibility

| Version | Status |
|---|---|
| Retail / disc 1.03 | Supported, tested |
| Steam | Supported. The launcher starts the game through Steam (`steam://rungameid/32370`). Patches are applied after the SteamStub DRM unpacks the game. |
| Other builds | Patches locate code by byte signatures, not fixed addresses |

Requirements: Windows 10/11, .NET Framework 4.x (built into Windows), 32-bit Visual C++ 2010 runtime (for HUD generation).

## Installation

1. Download the [latest release](https://github.com/Bashiku/KotOR-Borderless-Launcher/releases) and extract it into your game folder **or any folder**. Keep `KotorLauncher.exe`, `dinput8.dll` and `resources\` together.
  - In the game folder (next to `swkotor.exe`), the game is found automatically.
  - Anywhere else, the launcher looks for the disc, Steam or GOG installation. If it doesn't find the game, click **Select game...** and pick `swkotor.exe`. The launcher copies `dinput8.dll` and `kotorfix.ini` into the game folder.
2. Run `KotorLauncher.exe`, choose **Borderless**, click **Match monitor**, then **PLAY**.

After the first PLAY the fixes are also active when the game is started from Steam or from `swkotor.exe` directly.

Don't run other tools that attach to the game (other widescreen patchers, Borderless Gaming) at the same time. They patch the same code again and can freeze the game.

**Other UI mods:** [KOTOR Modern Restoration Patch](https://www.nexusmods.com/kotor/mods/1879) is detected automatically. The launcher then leaves the HUD to it and removes the HUD files it generated earlier. HUD files that belong to any other mod are never overwritten or deleted.

Change the resolution in the launcher. The HUD files are made for that resolution, so the in-game options list only offers that one.

## How it works
