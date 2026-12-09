# Borderlands 3 VR 2026.12.09b: map scale and margin

Owner feedback after trying the corner map: a bit small and too far into the top corner, so blurry. Asked for
scale and margin options (top or bottom margin for the bottom corners).

Source branch codex/hud-map-position-20261209 @ d24d3d3 (on top of 2026.12.09). Steam DLL B04949B5…, Epic DLL
C0F79115…, ctest 143/143 both, Epic layout audit 1539 PASS. New: Comfort > Map page (Position, Scale 60..160 %,
Margin 0..24 deg; INI HudMapScale / HudMapMargin); the corner card is ~18 % larger and ~8 deg closer to the centre
by default. Not run in the simulator; the Steam DLL is installed on the owner's PC (rollback in
C:/Users/Trilex/bl3vr-deploy-receipts/20261209b-map-scale). Epic never ran in an Epic game.

Package = live 2026.12.09 archives with only runtime/xinput1_3.dll replaced (stage.py). Versions
2026.12.09b-[dlss-]steam|epic-preview. Fixture exercise PASS for all four.

Published on installer-1.1.12: catalog.signed.json = 1.1.105 (no DLSS), c2 = 1.1.106, c3 = 1.1.107,
c4 = 1.1.108 (built from the live 1.1.101-104 that also carry the Pre-Sequel 20261209 package). Anonymous
re-download byte-identical, verify + verify-downloads PASS for all four. Notes section added to the release body.

Rollback: re-upload rollback-catalog-1.1.101 / -c2-1.1.102 / -c3-1.1.103 / -c4-1.1.104 as
catalog.signed.json / catalog-c2/c3/c4.signed.json on installer-1.1.12.
