## Crisol VR 0.9.5 | VR starts at any game resolution, better Virtual Desktop support

If you saw "Native XR initialization refused: -2147467259", this update is for you.

**Fixed**
- **VR did not start when the resolution in the game was different from your monitor's.** The game window and the headset picture no longer have to match.
- **Quest with Virtual Desktop while SteamVR or Meta Link is the default in Windows.** If the default is not running, the mod now tries Virtual Desktop first instead of starting SteamVR.
- Screen overlays hooked into the game's graphics no longer stop VR from starting.

**Changed**
- If VR cannot start, the message now says why and what you can do.

**How to update:** close the game, open [Trilex Mod Installer](https://github.com/trilex07/TrilexModInstaller/releases/latest/download/TrilexModInstaller-win-x64.zip), choose **Crisol VR** and click **Update mod**. You can keep your installer. Your VR settings stay.

**Quest with Virtual Desktop:** connect to the PC in Virtual Desktop first and keep the headset on. Then press **Run the game** in the installer.

**Good to know:** we tested this version in a simulator with a Quest 3 profile, not in a headset yet. If VR still does not start, please send the text of the message and the newest folder from `CrisolVR\Logs` in a private message. The logs contain folder names from your PC.

Support me: https://www.paypal.me/trilex007
