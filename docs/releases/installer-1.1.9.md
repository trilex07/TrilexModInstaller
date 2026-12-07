# Installer 1.1.9: game covers (2026-12-07)

Trepang2 VR had no picture in the game library: Steam keeps its art in hash-named subfolders of
`appcache/librarycache/<appid>/`, and the installer only looked for `library_hero.jpg` directly in the
app folder. `SteamRoots.FindCover` now also searches those subfolders and falls back to the header image.

- Catalogs unchanged: 1.1.65 / c2 1.1.66 / c3 1.1.67, byte-identical to `installer-1.1.8`.
- Built with the PSVR2 Toolkit packages embedded again (`artifacts/psvr2-upstream`, as in 1.1.7);
  the 1.1.8 build did not include them and downloaded them when needed.
- Checks: 121/121 tests; `--render-smoke` and `--psvr2-client-smoke` PASS on the published exe;
  rendered library page shows the Trepang2 cover on the build machine.

Rollback: mark `installer-1.1.8` as Latest.
