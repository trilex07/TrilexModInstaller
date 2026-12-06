## Tiny Tina's Wonderlands VR — Update 2026-12-07 (catalog 1.1.53 / 1.1.54)

No installer re-download needed: select **Tiny Tina's Wonderlands VR → Update** in Installer 1.1.5 or 1.1.6 (Steam version; the Epic package is unchanged).

- **Frame generation that holds 90:** the game renders 45 real frames per second and the mod adds one generated frame between each pair, so SteamVR gets a steady 90 without its own reprojection. Now on by default.
- **DLAA:** new DLSS modes **DLAA Low** and **DLAA High** (native-resolution anti-aliasing, NVIDIA RTX only). DLAA High is the new default; other GPUs fall back automatically.
- **Steadier picture in head turns:** generated frames are interpolated between two real frames, and during fast head turns the real frame is shown instead.
- The default render scale is now 0.9 to match the tested setup (RTX 5070, PSVR2). Settings you changed yourself are kept.

Frame generation needs DirectX 12. If you prefer the previous behaviour, set Frame generation to Off and DLSS to Off in VR Settings, or `Auto=0` under `[FrameGeneration]` and `DLSSMode=0` under `[Performance]` in `WonderlandsVR.ini`. Frame generation is still beta: it adds about one frame of delay to hands and weapons.


## Source and verification

- Built from TinyTinaWonderlandsVR commit `ded6cf3` (branch `codex/wonderlands-dlaa-presenter-20261205`, local), `xinput1_3.dll` `A37047089793D6358099ACC73C296C0CD25A0DEA783250CF60CCF94FF505C422` - the binary the owner tested in the headset (PSVR2, SteamVR, RTX 5070) on 2026-12-06. All other package files are byte-identical to the published `wonderlands-vr-steam-wheel-20261125.zip`.
- Profile keys changed or added (15): `Performance/DLSSMode=6`, `Stereo/ResolutionScale=0.900`, `Optimization/Profile=3`, `FrameGeneration/Auto=1`, `AutoBackend=2`, `AutoAdaptiveMult=0`, `AutoCrossGpu=1`, `AutoNeuralRepair=1`, `AutoGpuBudgetMs=0.0`, `TargetFPS=90`, `AutoFixedHold=2`, `AutoFixedHoldInterp=1`, `AutoFixedHoldMaxHeadDps=80`, `Experimental/OwnDevice12=1`, `Experimental/PresenterB12=0`.
- Not tested on other GPUs or headsets; the Epic package is untouched (`wonderlands-vr-epic-wheel-20261125.zip`).
- Installer fixture: `Trilex.Installer.Tools exercise` passed install, verify, reinstall, damage repair and uninstall.
- Published on release `installer-1.1.6`: `wonderlands-vr-steam-fg-20261207.zip` (`1.1.6-20261207`), `catalog.signed.json` and `catalog-1.1.53.signed.json` (`1.1.53`), `catalog-c2.signed.json` (`1.1.54`). Other games untouched (asserted in `mkcat.py`).
- Post-upload anonymous download check: SHA-256 match for all 4 assets, `Verified catalog 1.1.53` / `1.1.54`, `PASS verified download: vr-core` on both catalogs.

Rollback: re-upload the `1.1.51` / `1.1.52` catalogs from `artifacts/wonderlands-20261207/public-before/` as `catalog.signed.json` / `catalog-c2.signed.json` and delete `catalog-1.1.53.signed.json`.
