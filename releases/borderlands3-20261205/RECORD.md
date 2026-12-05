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
