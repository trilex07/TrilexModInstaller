# Rapture VR preview refresh — November 30, 2026

Installer 1.1.5 now points to the Rapture VR E090 candidate built from Rapture commit `6cb0e99cb4b9eaa830e3f808255d0653f547cd6b` and TXFG/HSFG commit `dca24c1`.

## Included frame-generation work

- Adaptive GPU-budget and refresh-period-aware scheduling.
- Recalculation when the headset refresh rate changes.
- Auto/native-first display-rate selection and safer stage-mask handling.
- Thin-silhouette/far-plane damping from the newer TXFG integration.
- E090 source support for the optional DLSS 4/4.5 route. The public package intentionally does not redistribute the proprietary NVIDIA NGX/DLSS runtime; HSFG and the non-NGX fallback remain available.

## Exact public identities

- Rapture module `rapture-vr-core-20261130.zip`: `2BEF1DDA8468EC529268F31160FBF7787D3E50D509C949C9F07C8A34090CA3E3`
- Signed catalog `catalog-1.1.37.signed.json`: `35BCE92FD80C69307B7CB45754660E82E1E9F1EF7ED626DD69E7CF1E4E912180`
- Installer executable: `06F89B5DDD0BBAB601915D951F693C8246868394A70F17B7503FF02F3D461F91`
- Stable installer ZIP: `12A8E91F25503DE033764BDC87EFB3FBACC3F102326DBA22C2ECD7F6C88C45B4`

The stable download remains:

`https://github.com/trilex07/TrilexModInstaller/releases/latest/download/TrilexModInstaller-win-x64.zip`

## Verification

- Rapture public build: 26/26 CTest cases passed.
- GPU HSFG smoke passed, including adaptive x3/x4, Auto display-rate and fallback paths.
- Installer: 117/117 tests passed.
- WPF render smoke: 8/8 English/Polish size and DPI cases passed.
- PSVR2 client smoke passed embedded-resource hashes, fresh per-user install/reinstall and manual-kit export; no hardware was initialized.

No game installation, Rapture gameplay run or physical headset acceptance was performed in this refresh. The preview label remains.
