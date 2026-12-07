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
