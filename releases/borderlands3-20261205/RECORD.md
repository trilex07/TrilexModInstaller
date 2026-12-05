# Borderlands 3 VR Steam module 2026.12.05 (catalog 1.1.41)

Published into release `installer-1.1.5` on 2026-12-05.

| Asset | SHA-256 |
|---|---|
| borderlands3-vr-steam-20261205.zip | F7C4D0B9302D3AC1537D762858C2DC150DAD5E51758A32025DA40E707CA3CD8D |
| catalog-1.1.41.signed.json (= catalog.signed.json) | 0218234B8E28E8498E0F3D91EED0C94BD01179D42CB9255C738D52E0FBA305C1 |
| runtime/xinput1_3.dll | E39B3BFB3F248D031CFDD25FD2C2795DBA246C4A623ACBCC084EBF4531AFFB02 |

- Source: trilex07/Borderlands3VR `codex/integration-20261204` @ 412e88b, build `build/r_int_vis/Release`.
- Loader and license texts reused byte-for-byte from the T2 zip (borderlands3-vr-steam-t2-20261129.zip).
- INI values: the owner's tested headset profile (Experimental section, 175 keys) without HandAimPitchDegPsvr2,
  with FoveatedRadius 40 and XrHsfgDiagnostics 0 as in T2. UseD3D12=1: DX12 is the tested path; on DX11 the
  D3D11 viewport path still runs first.
- Epic keeps `2026.11.29-epic-t2`.
- Rollback: re-upload catalog-1.1.40.signed.json as catalog.signed.json (sha 6BA4CD7B...).
- Verified: `verify` (pinned trusted-publisher.pem) -> 1.1.41; `verify-downloads ... borderlands3 vr-core` -> PASS.

## Epic preview module 2026.12.05 (catalog 1.1.42)

Published the same evening into `installer-1.1.5`; `catalog.signed.json` = catalog-1.1.42.

| Asset | SHA-256 |
|---|---|
| borderlands3-vr-epic-20261205.zip | 26B657731E20F305C6D5645E0675EFAAACDC052BAEFFF824B370E932269C6ADC |
| catalog-1.1.42.signed.json (= catalog.signed.json) | A02FB8625BED1C611C55794151894DF4D9552CC6FFC6C7E522A68FBD4CEE768F |
| runtime/xinput1_3.dll (Epic) | 667BEA319D45FB688A7EF1ACA40900630B0528B80392E47A6BAEF546494EF6BC |

- Source: Borderlands3VR `codex/integration-20261204` @ bea9ed2 (Epic overlay remap, `tools/epic_remap_20261205`),
  `-DBL3VR_TARGET_STORE=Epic` with the owner-supplied Epic executable 6c667058..., otherwise the Steam build options.
- Same INI values as the Steam module; DLL beforeSha256 666aaea1... as in T2. Steam module unchanged.
- Static evidence only: audit 1539 pins PASS, 39 vtable relations, Epic ctest 138/138. Not run in game.
- Rollback to Steam-only update: re-upload catalog-1.1.41.signed.json as catalog.signed.json.
- Verified: `verify` -> 1.1.42; downloaded Epic zip hash equals the catalog's archiveSha256.

## Hotfix 2026.12.05b for Steam and Epic (catalog 1.1.43)

Published into `installer-1.1.5`; `catalog.signed.json` = catalog-1.1.43. Scripts in `hotfix-1.1.43/`.

| Asset | SHA-256 |
|---|---|
| borderlands3-vr-steam-20261205b.zip | 413A9ADD3842CFC8E4512139B3D591A44AFE0F802BC6CC5585C3040F900DA8C8 |
| borderlands3-vr-epic-20261205b.zip | 99F96180AE4D9B8BD493B6C2E11B10D94031D02FCC725D490257288B799655FD |
| catalog-1.1.43.signed.json (= catalog.signed.json) | 7758240996ABDDA15B43F88086DACDE5FCE9935AE3868B87EF7307F5F47FAF48 |
| runtime/xinput1_3.dll (Steam) | 0689140A81DCD0F43FB8C053C0B711DA48DEA13608F1EDA41F10F1F47DDA9A1C |
| runtime/xinput1_3.dll (Epic) | E97C5B549892867EDDF1D96264EBEECDEA94EC9C56E9633C5BC91D53BC9C4E40 |

- Source: Borderlands3VR `codex/integration-20261204` @ efe1125 (Steam `r_int_vis`, Epic `r_int_epic`).
- Changes: both wheels on R3 (hold 0.5 s D-pad wheel, 1.2 s weapon wheel, R3 tap closes), L3 sprint only;
  right-shoulder weapon reach zone top raised to 0.40 m over the eyes, no button; NGX searches `BL3VR\` before the exe dir.
- Base files (loader, licenses, vrui) byte-for-byte from the 20261205 zips; README adds the R3/belt/shoulder controls.
  Same INI values and beforeSha256 as 20261205.
- nvngx_dlss.dll is NOT bundled: installer 1.1.5 accepts only its fixed BL3 target list (`Paths.Borderlands3Target`),
  so bundling DLSS needs a new installer build.
- Simulator: trial-248/249 (jakobs captures) pass: L3 sprint no wheel, D-pad wheel at 0.8 s, weapon wheel at 1.6 s,
  tap closes, two reaches swap VLA -> TOR -> MAL, cheek pose no swap, DLAA status=2. Epic: ctest 138/138, not run in game.
- Rollback: re-upload catalog-1.1.42.signed.json (A02FB862...) as catalog.signed.json.
- Verified: `verify` -> 1.1.43; `verify-downloads ... borderlands3 vr-core` PASS; downloaded Epic zip hash = catalog.
