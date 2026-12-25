## Left-handed mode in eight VR mods

You can now play left-handed in **Trepang2, Borderlands 3, Martha Is Dead, Tiny Tina's Wonderlands, Rapture, The Darkness II, Singularity and Borderlands: The Pre-Sequel**. Borderlands 3 and Wonderlands are updated for Steam and for Epic.

### How to update

1. Close the game and open [Trilex Mod Installer 1.1.17 for Windows x64](https://github.com/trilex07/TrilexModInstaller/releases/latest/download/TrilexModInstaller-win-x64.zip). If you already have 1.1.17, keep it.
2. Refresh the catalog and update your game.

### New in every mod

- **Left-handed mode** in VR Settings moves the gun, aim, laser and fire button to the left controller. The off-hand actions move to the right one.
- **Swap sticks** is a separate switch. It puts movement on the right stick and turning on the left one.
- **VR starts more reliably.** The mod now keeps trying for three minutes when the headset software is still starting. Before, it tried once and the game stayed flat.

Both switches are off by default. Left-handed mode in Singularity starts after you restart the game, and Wonderlands may ask for a restart too. Hand and gun models are not mirrored in most games, so some details still look right-handed.

### Also fixed

- **The Pre-Sequel 0.1.8:** VR no longer stays off when another program left OpenXR layer settings on your PC.
- **Borderlands 3 2026.12.25:** the mod no longer forces SteamVR when Meta's own OpenXR runtime is active and running.
- **The Darkness II 1.1.6:** in menus and question windows the trigger now clicks what the laser points at. Before, it could confirm "New Game" while you pointed at "Cancel". It also always gets you past the title screen.
- **Singularity:** the heal and TMD buttons work in left-handed mode.
- **Wonderlands 1.1.9:** on NVIDIA cards with DLSS or DLAA on, the right eye could stay black in the game world. That is fixed. The trigger also no longer fires the hidden gun while you hold the melee weapon.
- **Rapture 0.1.0-20261225:** the picture no longer goes black after repeated short stalls of the headset software.

### Testing and feedback

Every Steam version was played in a VR simulator with left-handed mode off and on. None of these builds has been tried in a headset yet, so please tell us how it feels.

The Epic versions of Borderlands 3 and Wonderlands passed the automated tests only. They were not started in the Epic games themselves.

Known limits: in Trepang2 a window lying over the game on your desktop catches laser clicks on the game's own menu. Close that window, or use the stick and the A button.

If something looks wrong, open an issue and include your game, store, headset and the mod's log file.
