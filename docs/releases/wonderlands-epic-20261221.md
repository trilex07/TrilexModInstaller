## Tiny Tina’s Wonderlands VR for Steam and Epic

**The Epic Games Store version now has the same sprint, directional audio and HUD options as Steam.** Both packages are **1.1.8-20261221**. Steam players who already installed today's update are up to date.

### How to update

1. Close the game and start [Trilex Mod Installer 1.1.15](https://github.com/trilex07/TrilexModInstaller/releases/latest/download/TrilexModInstaller-win-x64.zip) online to refresh the signed catalog. You can keep your existing 1.1.15 installer.
2. Choose **Tiny Tina’s Wonderlands VR** and the folder for your copy. If automatic detection misses Epic, select **Epic Games version** in the advanced options. The previous note about Steam scopes in 1.1.15 does not apply to these new settings.
3. Choose **Install mod → Install Basic VR**. The installer downloads the matching package. You can skip the individual ZIPs below.

### Turn and sprint

Choose **VR Settings → Controls → Move direction → Head + body**. Turn in your room, push the left stick forward and click it to sprint. The audio listener turns with your headset. Your controller still aims the weapon. **Body** and **Head** remain available.

### Keep the HUD in view

Choose **VR Settings → HUD / screens → Follow head**.

- **Off** keeps your current layout.
- **Panel** follows your head and keeps your wrist displays.
- **Full HUD** brings the minimap, objectives, ammo and stats onto the panel in front of you.

Both features are independent and off by default. Menus stay anchored for laser pointing. No eye tracking is required. If you manually disabled `WristHud`, restart once after first enabling either option.

### What we tested

Steam gameplay in the OpenXR simulator reached 720 cm/s after 90° turns both ways. The in-game audio listener turned with the player. If the pause menu reopens after leaving VR Settings, press **Back** again.

Epic passed 57 automated tests. Both packages passed installation, manual export and restore checks. A simulated interruption during an Epic upgrade also rolled back successfully. Epic gameplay and physical headset listening tests are still pending. Please include your store and headset with feedback.

Other games and the installer program are unchanged. [Martha Is Dead VR setup and launch options](https://github.com/trilex07/TrilexModInstaller/releases/tag/installer-1.1.15) remain available.
