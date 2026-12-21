# Wonderlands VR for Epic · December 21, 2026

This release adds Epic support for the Steam head steering and HUD options. The installer stays on 1.1.15. The signed network catalogs carry the new package. Launch online to refresh the catalog before installing.

## Inputs and result

- Release tag `installer-1.1.15-wonderlands-epic-20261221`. Parent release `installer-1.1.15-wonderlands-20261221`. Check the five signed parent catalogs against the GitHub asset digests and the pinned publisher key. Catalogs 1.1.154 through 1.1.158 advance to 1.1.159 through 1.1.163.
- The previous Epic module from `installer-1.1.14` has SHA-256 `8E0061051EF41B240A996CDA24EB4FEA6969A84127F53FD1E2340028C2481934`.
- Epic source commit `31abeaceba8ca13683108c90a0d30564b048d38d`, built with the EPIC game profile. Release DLL SHA-256 `33E65CA0840E51A1B057E3CEB21383A67CB22266B24BB3307CA12173D09122B3`.
- New Epic module `1.1.8-20261221` has SHA-256 `E333387BD9FC01E402A01F4007DC80F029DD26BC33F2C2B4F5BF3B3C6F12FBB6`. Only the runtime DLL, the two additional opt-in INI defaults and the necessary package metadata change. Existing INI preferences follow the installer's normal merge rules.
- The [Steam package](../wonderlands-20261221/README.md) stays at `1.1.8-20261221`, SHA-256 `819AD2F09615709A30C836F5971543B8480F05C8A55A6F8C69D26C285931545A`. Keep the store-specific packages separate. The default profile still matches Steam.

## Reproduction

Use a fresh `artifacts/wonderlands-epic-20261221` directory under the installer checkout. Put the verified parent catalog envelopes and previous Epic ZIP in `base`. Create `release` for the output and build Trilex.Installer.Tools in Release with its audited worker resources.

1. Run `python -I docs/releases/wonderlands-epic-20261221/stage.py stage <tested-DLL>` from the checkout root.
2. Use Installer.Tools `pack` on `module.json` and `stage` to create `release/wonderlands-vr-epic-20261221.zip`. Retain the generated package receipt locally.
3. Run the same script with `catalogs`. The previous Epic module omits optional fields. Check all defaults emitted by the packer and retain the compact catalog format. Sign all five payloads and verify each signature against `catalog/trusted-publisher.pem`. Run the script with `verify` to compare each signed payload in full against the intended changes.
4. Use Installer.Tools `exercise-wonderlands` on channel 5 for each store with hash-named packages in `packages/wonderlands`. Run `exercise-upgrade` from `previous.json` and the old Epic ZIP to the new package receipt and ZIP.
5. Confirm the parent tag and digests before promotion. Preserve the installer aliases, signed update manifest, Martha ZIP and Steam ZIP. Publish those files, the five envelopes and the new Epic ZIP. Compare all eleven public digests, verify the live catalog selection and download both packages.

## Verification limits

The Epic profile passed 57 host tests. The installer suite passed 127 tests in the parent build. The installer code is unchanged. The new signed channel 5 catalog passed install, byte comparison against manual export, verification and exact restoration on synthetic hosts for both stores. Each profile produced eleven files. The Epic package upgrade exercise covered interruption, rollback, repair and removal. Steam gameplay was measured in the OpenXR simulator. Epic gameplay and headset tests remain open.
