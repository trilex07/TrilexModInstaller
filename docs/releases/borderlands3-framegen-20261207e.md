# Borderlands 3 VR 2026.12.07e: frame generation on demand, off by default on Quest

Owner approval: "tak" (release 07e) with "frame gen na quest niech bedzie standardowo off". Owner rule:
on-demand frame generation is the norm for our frame generation.

Integration branch codex/framegen-on-demand-20261207 @ 94fbf2c (on top of 07d controls release):
OnDemandGate (XrFrameGenOnDemand, default 1) generates only while native frame intervals miss the
runtime display period; Quest (Touch profile without an active PSVR2 Toolkit driver) keeps frame
generation off unless XrFrameGenQuest=1; R3 / radial wheel diagnostics. Steam DLL F7A20154…, Epic DLL
521C815E…, ctest 143/143 both, Epic layout audit 1539 PASS. Sim trial-259 (gate), trial-260 (R3 hold
wheel), trial-262 (Quest default off: 0 synthesized frames; B tap/hold, crouch, R3 wheel PASS). Owner
headset sessions 2026-12-07 on 2244483C and 9556AD04 (R3 wheel 3/3).

Package = live 2026.12.07d archives with only runtime/xinput1_3.dll replaced (stage.py); profile
unchanged. Versions 2026.12.07e-[dlss-]steam|epic-preview. Fixture exercise PASS for all four.

Published on installer-1.1.12: catalog.signed.json = 1.1.73 (no DLSS), c2 = 1.1.74, c3 = 1.1.75,
c4 = 1.1.76 (all signed with the 1.1.12 Tools). Anonymous re-download byte-identical, verify +
verify-downloads PASS for all four. Notes section added to the installer-1.1.12 release body.

Rollback: re-upload rollback-catalog-1.1.69 / -c2-1.1.70 / -c3-1.1.71 / -c4-1.1.72 as
catalog.signed.json / catalog-c2/c3/c4.signed.json on installer-1.1.12.
