## Borderlands: The Pre-Sequel VR 0.1.7 · Steam · Build 494

**Head + body** lets your character turn with your headset. Find it under **VR Settings → Comfort → Movement direction**. The original **Body** and **Head** modes are still available. Your saved VR settings carry over.

### What changed

- **Smooth turning** stops sending turn input when you let go of the stick. Slow turns also respond more consistently.
- **Recenter** by clicking both sticks together or pressing the left stick first. This filters out the melee action. Click the right stick alone for melee. Sprint controls are unchanged.
- **Oxygen loss** now puts visor effects and damage cracks near the edges of your view to keep the center clear.
- **Frame timing** changes target occasional small hitches. The mod can briefly wait for the next headset update before starting another frame.
- **OpenXR startup** tries your active 32-bit runtime first and can fall back to another compatible runtime if the headset isn't detected. This leaves your Windows OpenXR settings alone.

### How to update

1. Close the game. Open [Trilex Mod Installer 1.1.15 for Windows x64](https://github.com/trilex07/TrilexModInstaller/releases/latest/download/TrilexModInstaller-win-x64.zip) online and refresh the catalog. If you have 1.1.15 already, keep it.
2. Select **Borderlands: The Pre-Sequel VR** and update to **0.1.7-20261222**. Keep SteamVR installed for setup.
3. Connect your headset before launching TPS. With Quest and Virtual Desktop, wait until you see your PC desktop in the headset. The mod can use VDXR directly. With SteamVR, wait for it to detect the headset.

### Testing and feedback

Quest 3 startup with Virtual Desktop was confirmed on the earlier build that introduced runtime detection. Build 494 passed automated tests, including a clean install, an upgrade from 0.1.6, rollback, repair and removal. The latest recenter, visor and frame timing changes still need headset feedback.

If your arms shift after recentering or you still see a visor overlay in the middle, please tell us your headset, OpenXR runtime, movement mode and what you were doing. For small hitches, please include your GPU and frame generation setting.
