## Borderlands: The Pre-Sequel VR 0.1.11 | VR starts with extra files in the XR folder

Thanks for the detailed report in [issue 21](https://github.com/trilex07/TrilexModInstaller/issues/21)!

- **VR no longer stays off because of the `PreSequelVR\xr` folder.** A leftover check from the test setup refused to start VR in a normal installation. It tripped on an extra file in that folder, a junction or symlink, a Steam library on an unusual drive or a very long path.
- Nothing else changes. Settings, controls, frame generation and bHaptics work as in 0.1.10.

Close the game, open [Trilex Mod Installer](https://github.com/trilex07/TrilexModInstaller/releases/latest/download/TrilexModInstaller-win-x64.zip), select **Borderlands: The Pre-Sequel** and click **Update mod**.

Tested in the Steam game with an OpenXR simulator and an extra file in the XR folder: 0.1.10 fails to start VR, 0.1.11 starts a VR session at the main menu. Gameplay and a physical headset were not tested with this build.

If VR still does not start, please attach the newest `PreSequelVR061-XR-*.log` from your `%TEMP%` folder to the issue.

Support me: https://www.paypal.me/trilex007
