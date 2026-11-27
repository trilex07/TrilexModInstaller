# Everybody's Gone to the Rapture VR — preview refresh (2026-11-25)

Status: **published 2026-11-25T22:59Z into the existing release `installer-1.1.5`** —
https://github.com/trilex07/TrilexModInstaller/releases/tag/installer-1.1.5. No new installer version, no new release.
Game state stays `preview` (nothing in this build has been through a physical headset by the tester).
Owner approval for signing and publishing the Rapture package and its catalog: given in chat on 2026-11-25.

## Build

RaptureVR master `1180001` plus the uncommitted E080–E082 working tree, exactly the build installed in the owner's game.
Answers the tester report on preview 20261123 (RaptureVR `docs/ENGINE_NOTES.md` E075–E082, `docs/BUGS.md`):
mono flat screen with AA in the pause menu, 16:9 intro video / cutscene / logo, wider subtitle canvas, the mod keeps the
user's graphics quality, pace guard with an even 60+30 / 45+45 cadence at 90 Hz, Colour boost and Standing/Seated in the
VR panel. Same 22 files and targets as the 2026-11-23 preview; only `Bin64/dinput8.dll` and `Bin64/RaptureVR.ini` changed.

- dinput8.dll `AAD73E17DC2CE4FE…`, openxr_loader.dll `66946EA6E9CC2649…` (unchanged), RaptureVR.ini `5B21A4141EAFD96A…`
- `python scripts/package-rapture.py --mod D:/projekty/rapturevr --tag 20261125 --release installer-1.1.5 --base <published catalog-1.1.23.signed.json>`
  → `artifacts/rapture-20261125/rapture-vr-core-20261125.zip`, 22 files, 7 877 451 bytes.
  The script now replaces the module of an existing `rapture` entry (it used to refuse a base catalog that already had the
  game) and asserts that every other field of that entry is unchanged.

## Catalog

- Base: published `catalog-1.1.23.signed.json` `133F8F9A…D94AA0` (newest on the release, re-read right before signing and
  again before upload; kept in `artifacts/rapture-20261125/public-before/`).
- `catalog-1.1.24.signed.json`: audit shows it equals 1.1.23 except `version` and `rapture/modules[vr-core]`
  (version `0.1.0-20261125`, downloadUrl `…/installer-1.1.5/rapture-vr-core-20261125.zip`, new size and SHA-256).
  Singularity, Darkness II, Wonderlands (Steam/Epic wheel) and Borderlands 3 (Steam/Epic left-eye) entries are untouched.
- `Tools sign … private/publisher.pem`, `Tools verify … catalog/trusted-publisher.pem`: `Verified catalog 1.1.24`.

## Release assets added (nothing replaced or deleted)

| Asset | SHA-256 | Bytes |
|---|---|---|
| rapture-vr-core-20261125.zip | 6038BDBA3E74DED9416C8F853BC7D4E2F92FA66A1312509D1750DB6D6F0DE315 | 7 877 451 |
| catalog-1.1.24.signed.json | 9D76CB4C797A67A14A3F5C559520F45FE9F79EC66584BDF71E49AC42C788C628 | 852 685 |
| SHA256SUMS-Rapture-20261125.txt | (lists the two above) | 188 |

## Verification

- Anonymous download of all three assets from `releases/download/installer-1.1.5/` into a fresh folder
  (`artifacts/rapture-20261125/public-download`): byte-identical to the local files, hashes as in the table.
- Downloaded catalog: `Verified catalog 1.1.24`; `Tools verify-downloads … rapture … vr-core`: `PASS verified download: vr-core`
  (the installer's own downloader fetched the module from GitHub and checked size, archive hash and file hashes).
- `releases/latest` = `installer-1.1.5`; newest versioned catalog on the release = 1.1.24.
- Evidence level of the mod build itself: L2 (OpenXR simulator) per RaptureVR notes; no L4 for this build by the tester.

## How it reaches users, and what is not verified

- The release's `catalog.signed.json` is still the unchanged 1.1.12 envelope (older apps refuse catalogs with newer games,
  see `installer-1.1.4.md`). Today's rounds 1.1.14–1.1.23 publish `catalog-<version>.signed.json` next to it; this round
  follows the same pattern.
- The committed `CatalogService` (`d41d026`) and the exe inside the published 1.1.5 bundles checked here read only
  `catalog.signed.json` online; the newest-`catalog-<version>.signed.json` lookup exists only in the uncommitted guided
  installer work in this checkout (`artifacts/guided-1.1.5/TrilexModInstaller.exe` contains it, the published
  Wonderlands-Coop bundle exe does not). So a published 1.1.5 app gets this build by importing
  `catalog-1.1.24.signed.json`, or automatically once an app with the versioned lookup is what users run.
  No refreshed installer bundle ZIP was built in this round (the published bundles still carry `rapture-vr-core-20261123`).
- Not done: an install of Rapture through the installer UI on the real Steam copy; headset check by the tester.

## Refreshed installer bundle (built 2026-11-26, uploaded 2026-11-27)

So that a plain download gives users this build without importing a catalog, a refreshed 1.1.5 bundle was assembled the
way the Borderlands 3 Left-Eye round did it (`scripts/assemble-rapture-bundle-20261125.py`, same installer version, same exe):

- Base: published `Trilex-Mod-Installer-1.1.5-Borderlands3-Left-Eye-win-x64.zip` `A268DB20…CE0310` (newest bundle, catalog 1.1.20).
- Changed: `catalog.signed.json` → published 1.1.24; `packages/rapture/vr-core.zip` → `rapture-vr-core-20261125.zip`;
  Wonderlands Steam and Epic packages → the published wheel archives (`DF6F6352…`, `3E4BC2B2…`, downloaded from the
  release and hash-checked against the catalog; the old `B7C9142C…` and `8B32735C…` archives removed);
  `README.md` / `RELEASE-NOTES.md` get a Rapture note on top; `SHA256SUMS.txt` rebuilt.
  The other 122 files, including `TrilexModInstaller.exe` and both Borderlands 3 packages, are byte-identical to the base.
- `artifacts/rapture-20261125/Trilex-Mod-Installer-1.1.5-Rapture-20261125-win-x64.zip`, 358 715 446 bytes… see
  `SHA256SUMS-Rapture-Bundle-20261125.txt`: `C52DB6BA4B7A2B77E2859F3004DA8734B1FE205FDB97D0AF3AB0F98EAB9370AD`.
- Portable smoke PASS: extracted bundle exe, fresh `TRILEX_HOME`, no installed .NET runtime, `--render-smoke` 8/8 rows;
  the screenshot shows 1.1.5, "Publisher signature verified · catalog 1.1.24" and the Rapture tile.
- Not done: upload to the release and a release-body note (needs the owner's go-ahead); a real install of Rapture
  through this bundle on the Steam copy.

### Upload result (2026-11-27, owner's go-ahead in chat)

- Release re-read before upload: newest catalog still 1.1.24, no asset of that name present.
- Added `Trilex-Mod-Installer-1.1.5-Rapture-20261125-win-x64.zip` and `SHA256SUMS-Rapture-Bundle-20261125.txt`; nothing replaced.
- Release body: a Rapture section with the download link prepended; the previous body follows unchanged
  (`artifacts/rapture-20261125/release-body-before.md` / `release-body-published.md`).
- Anonymous download back: bundle SHA-256 `C52DB6BA…9370AD`, checksum file identical; `releases/latest` = `installer-1.1.5`.
- Still not done: a real install of Rapture through this bundle on the Steam copy; headset check.
