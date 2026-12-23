# KotOR Borderless Launcher

[![Total Downloads](https://img.shields.io/github/downloads/Bashiku/KotOR-Borderless-Launcher/total?style=for-the-badge&logo=github&color=2ea44f)](https://github.com/Bashiku/KotOR-Borderless-Launcher/releases)
[![Latest Release](https://img.shields.io/github/v/release/Bashiku/KotOR-Borderless-Launcher?style=for-the-badge&logo=github&color=0969da)](https://github.com/Bashiku/KotOR-Borderless-Launcher/releases/latest)
[![Latest Downloads](https://img.shields.io/github/downloads/Bashiku/KotOR-Borderless-Launcher/latest/total?style=for-the-badge&color=1f6feb)](https://github.com/Bashiku/KotOR-Borderless-Launcher/releases/latest)

A portable launcher for **Star Wars: Knights of the Old Republic** (2003) that runs the game in a true borderless fullscreen window at any resolution, with the widescreen fixes the game needs on modern monitors.

KotOR only supports exclusive fullscreen (display-mode switch, slow alt-tab) or a small framed window. External tools that force a window borderless tend to fight with the game. This mod fixes the problem from the inside: a small `dinput8.dll` proxy that the game loads by itself at startup, before any game code runs, hooks the window and display-mode calls the game makes. Nothing is injected and swkotor.exe is never modified on disk.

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

```text
KotorLauncher.exe (C#, x86)
  ├─ writes kotorfix.ini (launcher + game folder) and the resolution into swkotor.ini
  ├─ generates the HUD layout + backgrounds into Override\ (if enabled)
  ├─ NVIDIA: sets the OpenGL present method in the game's driver profile (NVAPI, borderless only)
  ├─ copies dinput8.dll next to swkotor.exe (never overwrites another mod's dinput8.dll)
  └─ starts swkotor.exe normally (Steam build: steam://rungameid/32370)

dinput8.dll (C, i686, no CRT) - DirectInput 8 proxy
  ├─ loaded by swkotor.exe itself at startup (the game imports DirectInput8Create)
  ├─ forwards DirectInput8Create to the real system dinput8.dll
  ├─ does nothing when loaded by any other program
  ├─ hooks user32/gdi32: CreateWindowExA, SetWindowLongA, SetWindowPos, MoveWindow,
  │   AdjustWindowRect, ChangeDisplaySettingsA, ShowWindow, EnableWindow, SetDeviceGammaRamp
  │   (inline hot-patch / forwarding-stub hooks, IAT fallback; only calls made by the game are modified)
  ├─ signature-scans swkotor.exe and patches in memory:
  │   enable all resolutions · movie resolution · subtitle position · HUD layout selection · intro skip
  ├─ SteamStub (.bind section): defers patching until the game's CRT startup runs
  └─ logs every hook and patch to kotorfix.log
```

What is written to disk: `dinput8.dll`, `kotorfix.ini` and `kotorfix.log` in the game folder, the resolution/FullScreen values in `swkotor.ini`, and `Override\mipc210x7.gui`, `Override\fade.gui` and `Override\800x600*.tga` (HUD, screen fade and backgrounds). On NVIDIA cards, one setting in the game's driver profile is changed; the global profile is not touched. If you pick a graphics card, Windows' per-user graphics setting for `swkotor.exe` is written.

## Building from source

The DLL is built freestanding (no C runtime) with the LLVM tools from MSYS2's `clang64` environment. The launcher is built with the C# compiler that ships with .NET Framework 4.

Prerequisites:
- [MSYS2](https://www.msys2.org/) with the `clang64` toolchain (`clang`, `lld`, `llvm-dlltool`) in `C:\msys64\clang64`
- .NET Framework 4.x (`C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe`)

```sh
sh src/build.sh
```

This produces `dinput8.dll` and `KotorLauncher.exe` in the project root. Import libraries for the DLL are generated from `src/kernel32.def` and `src/user32.def`.

## Project layout

```text
KotorLauncher.exe      launcher (build output)
dinput8.dll            fix DLL, DirectInput 8 proxy (build output)
resources/             HUD/background generator and templates
src/
  kotorfix.c           DLL: DirectInput proxy, hooks, signature scanner, patches
  kotorfix.rc          DLL version info
  Core.cs              launcher logic: settings, HUD generation, proxy install, launch
  AssemblyInfo.cs      launcher version info
  launcher.manifest    launcher manifest
  Fade.cs              full-screen fade fix (fade.gui, read from the game's own archives)
  Gpu.cs               graphics card selection (Windows per-app setting)
  Nvidia.cs            NVIDIA driver profile setting (NVAPI)
  Ui.cs                launcher UI (custom dark theme, TR/EN)
  kernel32.def         import definitions for the freestanding DLL
  user32.def
  kotor.ico            icon
  build.sh             build script
```

## Support

This launcher is free and open source. If it saved you some hassle and helped get KotOR running smoothly on your setup, you can support my work with a coffee: [https://buymeacoffee.com/bashiku](https://buymeacoffee.com/bashiku)

## Troubleshooting

- **Game freezes on startup:** close any other tool that attaches to the game.
- **Borderless doesn't work on NVIDIA:** keep *NVIDIA borderless fix* on and start the game from the launcher once. If you chose *Prefer native* for the game in NVIDIA Control Panel, the launcher leaves it alone; change it there.
- **Wrong graphics card:** choose it under *Graphics card*. `kotorfix.log` shows the card in use (`OpenGL renderer`).
- **Brief white flashes in menus on NVIDIA:** if borderless also works without it, turn *NVIDIA borderless fix* off.
- **HUD looks like 800x600:** enable *Generate HUD + backgrounds*, keep `resources\` next to the launcher, and start the game from the launcher.
- **Antivirus warning:** the files are unsigned and patch the game in memory, which some antivirus heuristics flag generically. You can build them yourself from this repository.
- Anything else: open `kotorfix.log` in the game folder and include it in your issue.

## Credits

- **HaYDeN**: original KotOR widescreen research and the HUD/background generator in `resources/`.
- **BioWare & LucasArts**: Star Wars: Knights of the Old Republic. The launcher reads the game logo from your own installation; no game assets are included.
