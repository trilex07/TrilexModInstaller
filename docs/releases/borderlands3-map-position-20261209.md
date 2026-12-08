# Borderlands 3 VR 2026.12.09: map position (wrist or view corner)

Owner request: choose the wrist map in a corner of the view instead (VR Settings > Comfort > Map
position), then "prepare Epic too and publish the update in the installer".

Source branch codex/hud-map-position-20261209 @ 7b3c1e7 (on top of 07e). Steam DLL B2F2EA78…, Epic DLL
DF8E67AE…, ctest 143/143 both, Epic layout audit 1539 PASS (overlay unchanged). Not run in the
simulator. The Steam DLL is installed on the owner's PC for a headset check that was still open at
publish time; the Epic build has not run in an Epic game.

Package = live 2026.12.07e archives with only runtime/xinput1_3.dll replaced (stage.py); profile
unchanged (HudMapPosition=0 is the code default). Versions 2026.12.09-[dlss-]steam|epic-preview.
Fixture exercise PASS for all four.

Published on installer-1.1.12: catalog.signed.json = 1.1.97 (no DLSS), c2 = 1.1.98, c3 = 1.1.99,
c4 = 1.1.100. Anonymous re-download byte-identical, verify + verify-downloads PASS for all four. Notes
section added to the installer-1.1.12 release body.

Rollback: re-upload rollback-catalog-1.1.93 / -c2-1.1.94 / -c3-1.1.95 / -c4-1.1.96 as
catalog.signed.json / catalog-c2/c3/c4.signed.json on installer-1.1.12.
