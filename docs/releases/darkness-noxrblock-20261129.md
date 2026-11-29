# Darkness II VR: XR no longer gated on EXE hash (installer 1.1.5, catalog 1.1.34)

Runtime from Darkness2VR commit `b1ec5325` (branch fix/darkness2-no-xr-block-20261129, base release source 28337f67).
A player on a fresh Windows install had EXE D9B10FE8... and stayed flat (`external-fault-XR-blocked`). The SHA identity gate is removed; exact hook-site byte checks remain.

Simulator: the accepted EXE d46bb6cb ran on a D: chapter-lab copy and reached `OpenXR session ready` / `XR session running` with image-present `fault=0`, stable for >100k NIS pair samples. The lab DLL, INIs and player saves were restored and match their hashes. Not tested: an unknown EXE or a physical headset.

- Runtime DLL `C73FFEF6CC235A1D6F3515AE42A955849473A5D125E24F42F9D362B4D09136DB`
- Core archive `1CBA25D7ED7C373F29677CEE6F2AF22DEDC449EC1A693D72D19B5EA1F7237BD0`
- Signed catalog 1.1.34 `FAF063F03385964841CCA3D2D57C6244B3FF587BB418E115D3109E013B5CC74A`
- Portable bundle `C5CD77B88894401F6E040E5CF95911CA27213CB72C1D319C6B83CE92743FBDB5` (base: live canonical 6669C872, installer EXE unchanged)

Catalog diff vs 1.1.33: only the darkness2 vr-core version, URL, archive hash/size and d3d9.dll hash change.
The published assets (`catalog.signed.json`, canonical and named bundles) were downloaded again and match.
Rollback: re-upload `catalog-1.1.33.signed.json` as `catalog.signed.json` and the 6669C872 bundle as `TrilexModInstaller-win-x64.zip`.
