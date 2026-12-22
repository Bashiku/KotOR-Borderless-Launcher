# KotOR Borderless Launcher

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
