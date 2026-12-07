# Borderlands 3 VR 2026.12.07: player-report fixes

Integration branch codex/player-fixes-20261207 @ 8d16885 (Steam DLL 9CEF5293…, Epic DLL 15B9351C…,
ctest 140/140 both, Epic layout audit 1539 PASS). Owner approval: "tak z krotkim info co poprawione".

DLL only; every other file and the INI profile are byte-identical to 2026.12.05f (checked against the
downloaded 05f archives). Changes: trigger-hold reload assist on an empty magazine (native commit),
left Menu tap = ECHO / hold = pause in gameplay, recenter reseeds the rigid gameplay yaw plus a 25°/1.5 s
divergence guard, automatic recenter when the headset is worn again after an off/frozen pose, DLSS
status text distinguishes not-compiled / no RTX+DLL / render path.

Sim trial-255-player-fixes: assist 5/5 native reloads with pool refilled, Y = melee without reload
dispatch, Menu tap/hold frames, recenter. Fixture exercise PASS for all four packages.

Published on installer-1.1.6: catalog.signed.json = 1.1.55 (2026.12.07-*, no DLSS),
catalog-c2.signed.json = 1.1.56 (2026.12.07-dlss-*); based on live 1.1.53/1.1.54 (Wonderlands
2026-12-07 unchanged). Verified after download. Rollback: re-upload catalog-1.1.53 / c2-1.1.54.

Correction (same day): installers read the catalog from the *latest* release, which is installer-1.1.7
(Pre-Sequel preview, its own catalog 1.1.55 / c2 1.1.56). The live catalogs are therefore
installer-1.1.7: catalog.signed.json = catalog-1.1.57 (sha C416AB4F…), catalog-c2.signed.json = 1.1.58
(sha 051A8F0D…), built from the 1.1.7 catalogs (Pre-Sequel kept); module archives stay on installer-1.1.6.
verify + verify-downloads PASS for both. The 1.1.6 catalogs were restored to 1.1.53 / c2 1.1.54 and the
conflicting 1.1.6 assets catalog-1.1.55 / c2-1.1.56 deleted. Release notes moved to installer-1.1.7.
Rollback: re-upload rollback-117-catalog-1.1.55 / rollback-117-catalog-c2-1.1.56 to installer-1.1.7.
