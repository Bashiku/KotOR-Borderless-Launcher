KotOR Borderless Launcher - Installation
========================================

1. Extract this archive into your game folder or into any folder you like.
   Keep these files together in the same folder:
     KotorLauncher.exe
     dinput8.dll
     resources\

   - Game folder (the folder that contains swkotor.exe, e.g. ...\steamapps\common\swkotor):
     the launcher finds the game automatically.
   - Any other folder: the launcher looks for the disc, Steam or GOG installation. If it
     doesn't find the game, click "Select game..." and pick swkotor.exe.
     The launcher remembers it and copies dinput8.dll and
     kotorfix.ini into the game folder when you press PLAY.

2. Run KotorLauncher.exe.
     - Display mode: Borderless
     - Resolution: click "Match monitor"
     - Click PLAY (the Steam version is started through Steam automatically)

3. Optional: click "Desktop shortcut" to create a shortcut that starts the game directly
   with your saved settings. After the first PLAY, starting the game from Steam or from
   swkotor.exe also uses the fixes.

To uninstall:
  1. In the launcher, turn off "NVIDIA borderless fix" and set "Graphics card" to Automatic.
     This restores the driver and Windows settings.
  2. Click "Delete" next to "Generate HUD + backgrounds" if you want to remove the generated
     HUD files from the Override folder.
  3. Delete dinput8.dll, kotorfix.ini and kotorfix.log from the game folder, then delete
     KotorLauncher.exe and the resources folder.
