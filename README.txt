# KotOR Borderless Launcher

[![Total Downloads](https://img.shields.io/github/downloads/Bashiku/KotOR-Borderless-Launcher/total?style=for-the-badge&logo=github&color=2ea44f)](https://github.com/Bashiku/KotOR-Borderless-Launcher/releases)
[![Latest Release](https://img.shields.io/github/v/release/Bashiku/KotOR-Borderless-Launcher?style=for-the-badge&logo=github&color=0969da)](https://github.com/Bashiku/KotOR-Borderless-Launcher/releases/latest)
[![Latest Downloads](https://img.shields.io/github/downloads/Bashiku/KotOR-Borderless-Launcher/latest/total?style=for-the-badge&color=1f6feb)](https://github.com/Bashiku/KotOR-Borderless-Launcher/releases/latest)

> **Release Metrics Note:** GitHub provides cumulative asset `download_count` values via its Releases API (`https://api.github.com/repos/Bashiku/KotOR-Borderless-Launcher/releases`) and badge services above. There is no built-in daily chart or country breakdown; **Insights → Traffic** tracks repository views and clones rather than release downloads.

---

## Installation

1. Extract this archive into your game folder or into any folder you like. Keep these files together in the same folder:
   - `KotorLauncher.exe`
   - `dinput8.dll`
   - `resources\`
   - **Game folder** (contains `swkotor.exe`, e.g. `...\steamapps\common\swkotor`): the launcher finds the game automatically.
   - **Any other folder**: the launcher checks disc, Steam, or GOG installations. If not found, click **Select game...** and pick `swkotor.exe`. It remembers the path and copies `dinput8.dll` and `kotorfix.ini` into the game folder when you press **PLAY**.

2. Run `KotorLauncher.exe`:
   - Display mode: **Borderless**
   - Resolution: click **Match monitor**
   - Click **PLAY** (the Steam version starts through Steam automatically)

3. **Optional:** click **Desktop shortcut** to launch directly with saved settings. After the first **PLAY**, launching from Steam or `swkotor.exe` also applies the fixes.

---

## Uninstall

1. In the launcher, turn off **NVIDIA borderless fix** and set **Graphics card** to **Automatic** (restores driver and Windows settings).
2. Click **Delete** next to **Generate HUD + backgrounds** to remove generated HUD files from the `Override` folder.
3. Delete `dinput8.dll`, `kotorfix.ini`, and `kotorfix.log` from the game folder, then delete `KotorLauncher.exe` and the `resources` folder.
