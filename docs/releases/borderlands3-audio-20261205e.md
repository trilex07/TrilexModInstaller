# Borderlands 3 VR 2026.12.05e: audio listener follows the head

Integration commit 9f9a1e6 (Steam DLL B1A575BC…, Epic DLL 92A64E4F…, ctest 138/138, Epic
layout audit 1539 PASS). APlayerController's native audio listener override (bit 0 at
+0x780, weak component +0x784, location +0x794, rotation +0x7a0; same on Steam and Epic)
carries the tracked head pose on foot in first person. Simulator trial-253: for every head
yaw the game's own GetAudioListenerPosition (vtable +0xd50) returned the head yaw; R3 and
shoulder-swap regressions passed; rollback hashes verified.

Published on installer-1.1.6: canonical catalog 1.1.47 (`2026.12.05e-*`, no DLSS, accepted
by installer 1.1.5) as catalog.signed.json and catalog-1.1.47.signed.json; catalog-c2 1.1.48
(`2026.12.05e-dlss-*`). Each module zip passed fixture install/verify/reinstall/repair/uninstall.

Rollback: re-upload the 1.1.45 / 1.1.46 catalogs (`borderlands3-r3-20261205d/`) and delete
catalog-1.1.47.signed.json.
