# The Darkness II VR tentacle controls, December 3, 2026

Installer 1.1.5 now uses signed catalog 1.1.38. The update replaces only the
Darkness II VR Core DLL. The existing installer download and configuration
files keep their prior contents, including edits made by players.

## Tentacle aiming and throws

- Tentacle grabs use tracked aim for target selection. The existing gaze mode
  uses the controller ray when usable gaze is unavailable.
- Gesture throws keep the game's trajectory when it accepts a target. Free
  throws follow the measured hand swing.
- The release also includes the earlier fix for OpenXR failing to start when
  another layer bypasses the game's Present hook.

The new DLL comes from `cd956d6f`; see Darkness2VR handoff `9dc29dde` for the
simulator evidence. Add either setting under `[Input]` in `Darkness2VR.ini`.

- `TentacleControllerGuide=1` uses the left controller to aim the grab and
  displays its marker.
- `TentacleButtonThrow=1` enables L1 + L3 to throw a held prop along the left
  controller's aim. The gesture is available with either setting.

The simulator submitted the marker in stereo and kept the cylinder attached
during a turn. In the chord test, one button throw used the controller ray
and preserved the native speed of 100.000. Fixed-controller selection
between adjacent objects and physical headset acceptance are pending.

## Controls menu follow-up

Darkness2VR build `e704a3b6` adds **Left-hand tentacle aiming guide** and
**Tentacle throw: L1 + L3** under **VR Settings > Controls**. Each toggle
applies immediately after saving its existing `[Input]` key. Both default to
off. The local build passed the offline input, renderer and INI tests.
Catalog 1.1.38 still uses the manual INI settings listed above.

## Verification

- DLL SHA-256 `62D2B24216B10481530CE2A7DBE41615D77772650292AEC608CA616117BB6284`.
- `darkness2-vr-core-20261203-tentacle.zip`, 1,240,608 bytes, SHA-256
  `6FA3447F88D4A77D330F66C81EB662967D068E06D6C61A5014C80D09BDC27886`.
- Versioned and canonical catalog SHA-256
  `C5D0E4DAD785A8F61A4CB18E5247F298F7F2C2F9798C45A9FFC310E4FC04AAE6`.
- Current installer ZIP SHA-256
  `12A8E91F25503DE033764BDC87EFB3FBACC3F102326DBA22C2ECD7F6C88C45B4`.
- Production catalog readback verified against the pinned publisher key.
  The signed download matched the staged archive. The real package fixture
  passed install, verify, reinstall, repair and uninstall. Core tests
  passed 117/117, including the Darkness II INI preservation test.

The previous signed catalog is retained in release `installer-1.1.5` as
`catalog-1.1.37.signed.json`. Its Darkness II Core asset remains available.

## Catalog 1.1.39 publication

Installer 1.1.5 now serves build `e704a3b6` through the canonical signed
catalog. Players can use **VR Settings > Controls** to change both tentacle
options. Existing values in `Darkness2VR.ini` are carried forward.

- Module `1.1.5-20261203-darkness-controls` replaces only `d3d9.dll`.
- DLL SHA-256 `9D0A121C1E1EECA4C7C8FD9BDEF47DCB284BD96D4054A323FFC5BA1F53159DE3`.
- `darkness2-vr-core-20261203-controls.zip`, 1,240,964 bytes, SHA-256
  `8279920D3EBB6053398BB25A031F4388A3E0A3AB85FB2340BFE45ACF9DAE9C64`.
- Public signed catalog SHA-256
  `3B9180CFE4B00AB6E34B4BA01E02354FFCEFDB02C2C85498AF6A21D9A62AB432`.
- Verified the canonical catalog after redownload and the module through
  the installer downloader. The scoped catalog comparison preserved every
  other module. The package fixture passed install, verify, reinstall,
  repair and uninstall. The VR settings input, renderer and INI fixtures
  passed on the same source. Live gameplay and headset tests are pending.
- The previous catalog `catalog-1.1.38.signed.json` and its core package
  remain available for rollback. The canonical installer ZIP is unchanged.
