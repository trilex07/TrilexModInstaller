# Martha Is Dead VR 0.1.1 catalog update · December 21, 2026

This release fixes the start failure with the Recommended Steam entry and the on-screen text on other Windows builds. The installer stays on 1.1.15. Only the channel 5 catalog advances.

## Inputs and result

- Release tag `installer-1.1.15-martha-20261221`. Parent release `installer-1.1.15-wonderlands-epic-20261221`. Check its eleven asset digests on GitHub and the signatures of the five catalogs with the pinned publisher key.
- Only channel 5 lists Martha. Catalog 1.1.163 advances to 1.1.164. Channels 1 through 4 keep their published bytes.
- Source commit `800f46e875004d81089232f3c4423aba2605a3a7`, release DLL SHA-256 `C482660594FC5C27E3D67066194D0C6C4A983FA4E7D362B754A45A96857539B7`.
- Module `0.1.1-20261221`, `martha-vr-core-20261221b.zip`, SHA-256 `FD868006EC65FE8CC2292E3E496F2FB2BF2DBB12F15F1E2CC65B99A8AFBC3296`. It replaces the runtime DLL and the guide and adds the INI key `VR/ForceD3D11=1`. The loader, licenses and other defaults are unchanged.

## Reproduction

Use a fresh `artifacts/martha-start-20261221` directory. Put the parent assets in `base` and create `release`. Use Installer.Tools built in Release from the parent source.

1. Run `python -I docs/releases/martha-start-20261221/stage.py stage <tested-DLL>`.
2. Use Installer.Tools `pack` on `module.json` and `stage` to create the ZIP in `release`.
3. Run the script with `catalog`. Sign `catalog-c5.unsigned.json` into `release/catalog-c5.signed.json`, check it with `verify` against `catalog/trusted-publisher.pem` and run the script with `verify`.
4. Run `exercise-martha` on the signed catalog with the ZIP at `packages/martha/vr-core.zip`, and `exercise-upgrade` from `previous.json` and the old ZIP.
5. Confirm the parent is still the latest release. Publish the new catalog and ZIP with the ten other parent assets and compare all public digests. Run `verify-downloads` for martha vr-core.

## Verification limits

The mod passed 11 host test suites. In the OpenXR simulator the published build stopped with the reported renderer message under `-dx12 -dx11`. The new build started with that pair and with `-dx12` alone. A build altered to fail the old Windows-specific check reproduced the reported subtitle position. The new build drew Italian subtitles and HUD icons in both eyes, with DLAA on and off. The signed catalog passed the synthetic install, export, rollback, repair and removal exercise and the package upgrade exercise. No headset test has been made with this build, and the player's own log is still missing.
