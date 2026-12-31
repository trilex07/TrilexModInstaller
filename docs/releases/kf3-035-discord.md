## Killing Floor 3 VR 0.3.5 | Smoother frame pacing

This update tackles a recurring hitch that could show up every 300 frames, about once every 3.3 seconds at 90 Hz.

- Spread routine graphics checks across frames and reduced CPU work around lights and shadows.
- Reduced DirectX 12 overhead. The update keeps your existing graphics settings and controls.
- Added an optional **Clarity** profile for Quest 3 and PS VR2. Run `Play-KF3VR.cmd -Clarity` from the game's `KF3VR` folder. Launch normally to return to your usual profile.

**Simulator results** on an RTX 5070 and Ryzen 7 7700 averaged 72.0 FPS on Quest 3 and 89.9 FPS on PS VR2 in short combat tests with Clarity and frame generation off. Occasional frame-time spikes remain. Headset performance may vary.

Close the game, open [Trilex Mod Installer](https://github.com/trilex07/TrilexModInstaller/releases/latest) and update **Killing Floor 3 VR**. The CPU improvements apply automatically. Offline solo only.

Support me: https://www.paypal.me/trilex007
