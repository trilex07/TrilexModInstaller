Borderlands 3 VR • RTX 4080 / PSVR2 test
Windows x64 • Existing BL3VR installation with DLSS required

1. Close Borderlands 3. Extract the ZIP and open BL3VR-Native-Test.exe.
2. Check the detected path. If needed, use Browse to select the original Borderlands3VR.ini in your game folder under OakGame\Binaries\Win64. Do not select the anonymized diagnostics copy.
3. Click Apply test profile. The tool saves and checks a backup next to the INI, then updates the INI only. Keep the backup private. It contains your local paths.
4. Restart the game. Keep SteamVR at 90 Hz. Use the same area for at least 2 minutes and make several slow right-stick turns. Leave SteamVR resolution and the in-game optimization presets alone for this comparison.

Please report your average FPS, how the turns feel, and whether you still notice a dip lasting several seconds roughly every 35 seconds. If performance is steady near 60 FPS, please include a screenshot of the in-game frame rate limit and V-Sync. If you send another diagnostics ZIP, remove personal paths and leave out the .bak files.

This test turns off frame generation, half-rate pacing, adaptive multiplication and the search for the 3D grenade model. Grenade controls remain available. HSFG (backend 2) is saved in case you switch frame generation on later. The program selects DLAA, a 20% DLAA area and eye-tracked foveation with a 20% radius. Eye tracking needs a working gaze signal. It keeps the existing resolution, controller settings, OpenXR paths and graphics API.

To undo the test, close the game, open this tool again, choose Restore backup and select the original Borderlands3VR.ini.native90-*.bak from the same directory. The tool checks the original hash and backs up the current INI before restoring. Do not rename the backup files.

This is an unsigned support build. It works offline, requires no game DLL replacement and never starts the game.
