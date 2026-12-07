# Borderlands: The Pre-Sequel VR in installer 1.1.7 (2026-12-07)

Status: built and verified locally. **Not published**; waiting for the owner's decision.

## What changed in the installer

- New game `presequel` (`PreSequelGameAdapter`, Steam 261640, x86, state `preview`).
- Per-PC profile values generated at install time: OpenXR loader, SteamVR x86 runtime
  manifest, XR directory and ownership id (`PreSequelRuntime`).
- `PreSequelUserSettings`: sets the 5008x2816 stereo render size and turns off AO,
  decals, distortion and depth of field in `WillowEngine.ini`; uninstall restores the
  previous values unless they changed since. First install writes starting `vr-settings.ini`
  only if absent.
- The Visual C++ x86 check also requires `msvcp140_2.dll` for this game (the proxy imports it).
- PS VR2 trigger bridge added to the per-user PSVR2 clients (embedded in the installer).
- Library grid in the advanced window is now 3x2.
- After an install (guided and advanced windows, all games): the status says it is finishing,
  then a "Done" message states that the installation is over and what to do next. Before
  this, declining PS VR2 Toolkit changed nothing on screen during the library scan.

## Mod payload

- `d3d9.dll` SHA-256 `84EFE2ED6D53F9EF87D6A38EF7E54BE2D25818413C0B98EC16CA40FC2745CE10`,
  the build installed and played on the owner's PC.
- Source: `D:\projekty\presequel-txrfg-m11` at `38f488b` **with uncommitted changes**
  (vehicles, DLAA, stereo post-process, HUD). Snapshot: `artifacts/presequel-20261207/source-snapshot`
  (`uncommitted.patch` CF56519F..., `untracked.zip` 4D5B2CDF...). Also depends on
  `D:\projekty\txfg-x86-d5f6df8` (5804dc0). Commit the mod source before the next change.
- Profile: `docs/releases/presequel-20261207/inivalues.json` (259 values from the live profile).
- DLAA helper (`tpsvr_dlss/`) not included: DLAA is off by default and the helper is an
  executable that installers 1.1.5/1.1.6 would reject in the catalog.
- `LICENSE-PreSequelVR.txt` is MIT, following the other Trilex mods.

## Artifacts (artifacts/presequel-20261207, not committed)

| File | SHA-256 |
| --- | --- |
| presequel-vr-core-20261207.zip (= bundle/packages/presequel/vr-core.zip) | 6F189373373889A74CA65A0DD3DAE1A8053FFD3130F473F8E95A314B8661C8FD |
| bundle/TrilexModInstaller.exe (1.1.7) | CE6B5EC33C13C77C7C76398C5C2FF99F30C77F1605888D60DE3FA3F871232807 |
| catalog-1.1.55.signed.json (canonical) | D156601F24D52FE590C0C23553FAC0B7EB2793357E9690F867B220FEAA520C91 |
| catalog-c2.signed.json (1.1.56, = bundle/catalog.signed.json) | 8A01B30B9DDD17903115937005152EBD9D58F68F83C81E7178EED6E8D194A1E1 |

Base catalogs: public 1.1.53 (F2E5DB89...) and 1.1.54 (AB62A8AA...), checked against
GitHub on 2026-12-07.

## Verification

- Core tests 120/120 (two consecutive runs; one earlier run had an access-denied on a
  directory move in the existing manual-export test).
- `pack`, `exercise`, and `exercise-presequel` with the signed catalog: install, profile
  read back with `GetPrivateProfileStringW`, XR directory rules, manual export, settings
  apply/restore byte-exact on a copy of an original `WillowEngine.ini`, uninstall.
- Canonical 1.1.55 accepted by 1.1.5-era and 1.1.6 code; channel 2 is rejected by
  1.1.5-era code both before and after (by design).
- Published exe: `--psvr2-client-smoke` and `--render-smoke` pass; guided screens rendered.
- After adding depth of field and the `msvcp140_2.dll` check: tests 120/120, republished
  exe passes both smokes (`exercise-presequel` not repeated).

### Clean-settings install on the owner's PC (2026-12-07, XR simulator)

Mod removed and game configs deleted (saves kept), the game started once without the mod,
then installed with the bundle exe (build before the "Done" message, C8089D46...; same
package and Core code). Harness and evidence are kept locally, outside the repository.

- 10 files hash-match, 259 profile values match, per-PC OpenXR paths and XR directory
  written, `WillowEngine.ini` settings applied.
- Two launches through Steam and the 2K launcher (PLAY, "No"): backbuffer 5008x2816,
  XR session FOCUSED, menu on the cinema screen with the laser, world in stereo with
  hands, weapon, reticle and firing, pause menu with VR SETTINGS.
- One first attempt at launch 2 failed (`stage=fresh_owned_DVR_XRSIM_DIR`) because the
  harness wrote its command file into the XR directory during XR start. Test race.
- Only `NativeMonoXrManifest` was changed for these launches (SteamVR manifest replaced
  by the simulator manifest). The SteamVR path was written correctly but not launched.
- Uninstall removed the DLL and profile and returned the engine settings to the fresh
  values. Left behind: empty `PreSequelVR\xr`, the observer log and
  `WillowEngine.before-vr.ini`.
- The "Done" build (CE6B5EC3...) was installed once more: PS VR2 question 2 s after the
  install, "No", "Done" message 2 s later. Not launched in the game with this build.
- Previous state restored and hash-verified.
- **NOT RUN:** SteamVR and a physical headset.

## Publishing (when approved)

1. Re-download the then-public catalogs; run `stage.py`, `pack`, `mkcat.py` (new versions), `sign`.
2. Create release `installer-1.1.7` with the exe, `presequel-vr-core-20261207.zip`,
   `catalog.signed.json`, `catalog-<ver>.signed.json` and `catalog-c2.signed.json`
   (the package URL in the catalog points at this tag).
3. Anonymous re-download and hash check.

`releases/latest` then moves to `installer-1.1.7`: other mod updates must publish their
catalogs there, not on `installer-1.1.6`.

Rollback: un-mark the new release as latest (`installer-1.1.6` assets stay unchanged) **and**
publish a catalog with a higher version without `presequel` on the then-latest release;
installers that already fetched 1.1.55/1.1.56 keep the newer cached catalog.
