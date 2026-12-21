# Steam catalog update for Wonderlands VR

Release tag `installer-1.1.15-wonderlands-20261221`. Keep the published installer 1.1.15 binary distribution and self-update manifest. The signed network catalogs update the game module. The original bundle has a local catalog from the previous release, so refresh online before installing the new module. The installer targets five catalog channels.

## Inputs and result

- Use the published `installer-1.1.15` assets. Check their hashes against GitHub release metadata, then verify all five envelopes using Installer.Tools and the pinned public key. Versions 1.1.149–153 become 1.1.154–158 respectively.
- Start from the Steam package in `installer-1.1.14` with SHA-256 `68B08DB64EE0748B225F17155D14A3A0E0CE443FA6A140B3F8D07E97BF568F5C`. Replace only the tested DLL and add the two profile keys `Input/HeadSteering=0` and `HUD/FollowHead=0`. Keep every other preference, build probe, Epic profile and other game intact.
- Steam source commit `83e1463f7b31a27eb4789ce8c5a202bee648cb24`. Tested DLL SHA-256 `616AE6711E157847A21BA90D41BD18050573E571D232138542482DB52CF684C5`.
- Steam module `1.1.8-20261221`, SHA-256 `819AD2F09615709A30C836F5971543B8480F05C8A55A6F8C69D26C285931545A`. The Epic module remains `1.1.7-20261213`.

## Reproduction

From the repository root use a fresh `artifacts/wonderlands-20261221` staging area. Place the verified catalog envelopes and previous Steam ZIP in `base`. Build Trilex.Installer.Tools in Release with the existing audited worker resources.

1. Run `python -I docs/releases/wonderlands-20261221/stage.py stage <tested-DLL>`.
2. Run Installer.Tools `pack` on module.json and stage into release/wonderlands-vr-steam-20261221.zip. Keep the generated .module.json beside the ZIP for the checks, outside the public upload list.
3. Run stage.py with `catalogs`. Sign each unsigned JSON with the normal publisher tool. Verify each resulting envelope in release against catalog/trusted-publisher.pem before running stage.py with `verify`. This compares the entire signed payload with the expected per-channel delta.
4. Use Installer.Tools `exercise-wonderlands` on channel 5 for Steam and Epic with the hash-named packages under packages/wonderlands and separate fresh fixtures. Use `exercise-upgrade` from previous.json and the original Steam ZIP to the packed Steam module. No installed game is needed for either fixture.
5. Check the current latest tag and asset hashes again before promotion. Preserve the existing installer ZIP aliases and update manifest. Verify the signed public catalogs and run `verify-downloads` for wonderlands vr-core after publication.

## Evidence

All 55 mod tests and 127 installer tests passed. Managed installation and manual export matched on 11 files per profile, followed by exact restoration. The Steam upgrade test covered interrupted update rollback, repair and removal. The OpenXR simulator tested Steam gameplay. The installer fixtures used synthetic executables. No Epic gameplay or physical headset acceptance is claimed.
