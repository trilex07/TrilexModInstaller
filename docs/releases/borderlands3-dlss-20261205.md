# Borderlands 3 VR DLSS runtime, installer 1.1.6, December 5, 2026

Installer 1.1.6 (`1.1.6+93f62c0`) is the published 1.1.5 executable's source
(snapshot commit 0b18747) plus commit 93f62c0: two new Borderlands 3 targets
(`BL3VR/nvngx_dlss.dll`, `BL3VR/LICENSE-NVIDIA-RTX-SDK.txt`) and catalog channel 2.

- Installer 1.1.5 validates every module path, so one unknown target rejects the
  whole catalog. The DLSS catalog is therefore published as `catalog-c2.signed.json`
  (1.1.44), which only 1.1.6+ reads when it is newer than the canonical catalog.
  `catalog.signed.json` in this release is a copy of catalog 1.1.43 for 1.1.5 clients.
- Modules `2026.12.05c-dlss-steam` / `2026.12.05c-dlss-epic-preview`: the 05b runtime
  byte for byte plus NVIDIA DLSS 310.9.16 (`d00b5b0a…`) and its license. INI profile
  identical to 05 and 05b.
- Verified after upload: both catalog signatures, the public latest ZIP against its
  SHA256SUMS, both module ZIPs by SHA-256, fixture install/verify/reinstall/repair/
  uninstall for Steam and Epic, published-bundle WPF smoke 8/8.
- The tag `installer-1.1.6` points at 6714172 (first build from 116b94d, which lacked
  the PSVR2 Toolkit experimental-4 setup); the assets were replaced with the 93f62c0
  build before the release was re-marked Latest.

Rollback: mark `installer-1.1.5` as Latest. Hashes and staging scripts are in
`borderlands3-dlss-20261205/`.
