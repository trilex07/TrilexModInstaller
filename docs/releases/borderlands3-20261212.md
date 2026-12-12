## Borderlands 3 VR • 12 December 2026

Choose **Borderlands 3 VR → Update** in Trilex Mod Installer. This update covers Steam and Epic Games Store and follows 2026.12.09c.

- **Walking and turning.** Pushing forward follows the direction you are looking. Legs turn with you as you move. A sustained difference between the game and headset headings no longer forces an automatic camera turn. L3 + R3 still recenters.
- **Missions.** Show the objective direction, marker and adjustable mission text. The text is cropped around the minimap. The HUD is more stable when switching grips and inspecting loot.
- **Enemy health.** Health bars appear above enemies, with improved handling of duplicate bars and native HUD elements that could flash in the middle of the view.
- **Damage and feedback.** Red trails indicate incoming damage in place of blue arrows. Blood and elemental effects stay near the edges. Controller feedback covers hits and firing.
- **Graphics.** The five-tab VR menu includes optional **DLAA Foveation** on DX11 with compatible NVIDIA hardware and the DLSS package. Select DLAA and adjust the area from 20 to 60%. With supported eye tracking the area follows your gaze. Otherwise it stays centered. DLAA can run with frame generation off.
- **Frame delivery.** Improved stereo frame pacing, on-demand frame generation and HUD scanning. Busy fights can still dip below the headset refresh rate.

**Testing** — Steam gameplay tested with an OpenXR simulator. Final headset feedback is welcome. Epic packages were tested offline only. Please report your store, headset, runtime and any issues with walking, HUD or frame pacing.

## Release verification

Published through [the 1.1.13 online catalog](https://github.com/trilex07/TrilexModInstaller/releases/tag/installer-1.1.13).
No installer binary update. Channels 1.1.113–116 became 1.1.117–120.
Only the two BL3 profile modules and catalog versions changed. The previous
archives were verified against the 9 December signed catalogs. The staging
script uses those archives and the two new store builds. Its root must
contain the old signed catalogs under live/.

Each package passed a clean transaction exercise and exercise-upgrade
from 2026.12.09c. The latter interrupted the update, verified restoration
of predecessor bytes, then checked update, reinstall, damage detection,
repair and removal on a synthetic fixture. Both builds passed 146 CTest
cases. All packages and signed catalogs were downloaded again and compared
byte for byte. Local rollback material is retained with the release run.

| Package | SHA-256 |
| --- | --- |
| borderlands3-vr-epic-20261212-nodlss.zip | 421a2207365aa3eb511114b325644c4dafa70a6a785d6a470e08f18e4092cf0f |
| borderlands3-vr-epic-20261212.zip | 53ad47ac295dbd171593bf7077bd9d742db570a865d13525e107c146e0c0196f |
| borderlands3-vr-steam-20261212-nodlss.zip | 0aa067e9425d615ed9ea1e86e57ac3c6cdb05b6a7ff68724efa685880f563212 |
| borderlands3-vr-steam-20261212.zip | e50696bbcde91f3b5cc9e5cb092a0ccb065dbf6ffa1f088e40f60ae867f3ecf9 |
