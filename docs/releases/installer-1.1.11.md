# Installer 1.1.11: Rapture VR with DLAA (2026-12-07)

The Rapture VR mod offers DLAA in its VR panel but the package had no `nvngx_dlss.dll`, so players
could not use it. Installers up to 1.1.10 reject that file as a Rapture target, so the new package is
published on **catalog channel 4** (`catalog-c4.signed.json`, 1.1.68), read from installer 1.1.11.

- Package `rapture-vr-core-20261207.zip` (`0.1.0-20261207-dlss`): the 2026-12-06 package plus
  `Bin64/nvngx_dlss.dll` (310.9, `D00B5B0A…`, the file the mod is built with) and its licence.
  Default anti-aliasing is unchanged (TAA).
- Channels 1-3 unchanged (1.1.65 / 1.1.66 / 1.1.67). **Later catalog changes must update all four.**
- Checks: 123/123 tests; package fixture install/verify/reinstall/repair/uninstall; installer smoke
  tests; real self-update from the published 1.1.10. DLAA itself was not run in the game.

Rollback: mark `installer-1.1.10` as Latest.
