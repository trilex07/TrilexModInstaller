# Mission arrow: Borderlands 3 VR 2026.12.07c and Wonderlands VR 1.1.6-20261207b

Owner request (2026-12-07): update the installer packages. Each package is the live one with only
`runtime/xinput1_3.dll` replaced; no profile key changes (`MissionArrow` defaults to off).

- Borderlands 3: branch `codex/mission-arrow-release-20261207` commit 7ef401e = published 596be4a +
  mission arrow. Steam DLL 5C5DAA32..., Epic DLL 8375D9F0..., ctest 142/142 both, Epic layout audit
  1539 PASS. Text strings differ from the 07b DLLs only by the arrow and one shortened Comfort label.
  Simulator smoke trial-09 (Steam): save loaded, arrow drawn in both eyes. Epic: static checks only.
  Note: an earlier build of the arrow on an older base hung once in the simulator after "Continue"
  (trial-06, cause not found); three later loads did not.
- Wonderlands Steam: commit 10669b8 = published ded6cf3 + mission arrow, DLL DD637F09..., ctest 55/55,
  simulator checked (arrow, head turns, pause menu, live toggle). Epic package unchanged.
- No headset run of the arrow yet.

Fixture exercise PASS for all five packages. Published on installer-1.1.7: catalog 1.1.61 (canonical)
and c2 1.1.62; anonymous re-download byte-identical, catalogs verified, `verify-downloads` PASS.

Rollback: upload `rollback-catalog-1.1.59.signed.json` as `catalog.signed.json` and
`rollback-catalog-c2-1.1.60.signed.json` as `catalog-c2.signed.json` on installer-1.1.7 (--clobber).
