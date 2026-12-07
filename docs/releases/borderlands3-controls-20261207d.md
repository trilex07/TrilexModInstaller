# Borderlands 3 VR 2026.12.07d: B / Circle weapon button, right stick down crouch

Owner approval: "tak i controols wtedy zapdutuj tez w grze" (layout, same on PSVR2, Controls page) and
"Tak" (release). Integration branch codex/controls-release-20261207 @ 8521c55 = mission arrow release
7ef401e + BWeaponButton. Steam DLL A7BF61B5…, Epic DLL 6E44E02F…, ctest 143/143 both, Epic layout audit
1539 PASS. Sim trial-257 PASS (B tap swaps, B hold wheel, stick-down crouch) and merged smoke trial-258.

Package = live 2026.12.07c archives (mission arrow) with only runtime/xinput1_3.dll replaced and
iniValues Experimental/BWeaponButton = 1 added (stage.py). Versions 2026.12.07d-[dlss-]steam|epic-preview.
Fixture exercise PASS for all four.

Published on installer-1.1.12 (latest): archives borderlands3-vr-{steam,epic}-20261207d[-nodlss].zip,
catalog.signed.json = 1.1.69 (no DLSS), c2 = 1.1.70, c3 = 1.1.71, c4 = 1.1.72 (DLSS), built from live
1.1.65-1.1.68 with only the Borderlands 3 modules replaced (mkcat.py). c3/c4 signed with the 1.1.12
Tools (installer-1.1.12-catalog-fetch worktree) because the older Tools reject their newer entries.
Anonymous re-download byte-identical, verify + verify-downloads PASS for all four catalogs. Notes
section added to the installer-1.1.12 release body.

Rollback: re-upload rollback-catalog-1.1.65 / rollback-catalog-c2-1.1.66 / rollback-catalog-c3-1.1.67 /
rollback-catalog-c4-1.1.68 as catalog.signed.json / catalog-c2/c3/c4.signed.json on installer-1.1.12.
