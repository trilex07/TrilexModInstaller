# Wonderlands VR Epic: mission arrow (catalog 1.1.63 / c2 1.1.64, 2026-12-07)

Requested by the owner after the Steam publication (`mission-arrow-20261207c.md`).

- Package `wonderlands-vr-epic-wheel-20261207.zip`, version `1.1.5-20261207`, on release `installer-1.1.7`.
- Only `runtime/xinput1_3.dll` changed against `wonderlands-vr-epic-wheel-20261125.zip` (C25D04FB -> E9DEB827).
- Source: `057100e` on local branch `codex/mission-arrow-epic-20261207` (parent `0c18bbe`, the source of the
  previous Epic package), worktree `Tiny Tina VR/tools-local/epic-wheel-arm-20261125`.
  CMake profile `WVR_GAME_PROFILE=EPIC`.
- Checks: 46/46 CTest; static CRT; DLL strings differ from the previous DLL only by the arrow and build time;
  package fixture install/verify/reinstall/repair/uninstall PASS; uploaded asset digests match; signed catalogs verify.
- Catalog change: only the Wonderlands Epic module (version, URL, sizes, archive and DLL hashes).
- Not verified: the Epic build has not run in an Epic game, in the simulator or in a headset.

Rollback: upload the two `rollback-*.signed.json` files in `mission-arrow-epic-20261207/` as
`catalog.signed.json` / `catalog-c2.signed.json` with `--clobber` (or sign a higher catalog version with the
previous Epic module). Rebuild: `mission-arrow-epic-20261207/stage.py`, then `pack`, `exercise`, `sign`.

## Moved to installer 1.1.8 (same day)

Release `installer-1.1.8` (Trepang2 VR) became Latest while the upload above was running, with catalogs
1.1.61 / 1.1.62 / 1.1.63 that still carried the previous Epic module, so players never received 1.1.63 / 1.1.64
from `installer-1.1.7`. The same Epic module was then published on `installer-1.1.8`:

| Channel | Before | Now | SHA-256 |
| --- | --- | --- | --- |
| `catalog.signed.json` | 1.1.61 | 1.1.65 | `be096ffa0d09e85e8f142eba960d6502fc79318a9634c8c3a218cee1424e23ce` |
| `catalog-c2.signed.json` | 1.1.62 | 1.1.66 | `13a78be37bab96562a5d3f658d56225723e7c61a5dd775bf2cdfe48b2d0196f3` |
| `catalog-c3.signed.json` | 1.1.63 | 1.1.67 | `410cf5b8eeef5f17d6f380d3b3559092cee16c3ff48812035ae02eb9966cc585` |

Only the Wonderlands Epic module and the catalog version differ (`mission-arrow-epic-20261207/catalogs-118.py`).
Uploaded digests match and the public `releases/latest/download` links serve the new files.
The next catalog must be built from these and numbered above 1.1.67.
Rollback: sign a higher version with the previous Epic module; the previous catalogs remain on the release
as `catalog-1.1.61`, `catalog-c2-1.1.62` and `catalog-c3-1.1.63`.
