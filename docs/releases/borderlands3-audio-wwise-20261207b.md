# Borderlands 3 VR 2026.12.07b: Wwise listener follows the head

Integration branch codex/audio-wwise-listener-20261207 (37b445c fix, loader_deploy allow, 596be4a trial
doc). Steam DLL 5680CE19…, Epic DLL D7EFD401…, ctest 141/141 both, Epic layout audit 1539 PASS.
Owner approval: "ydaj" (release with the flag on).

Root cause: BL3 audio is Gearbox WwiseAudio; the listener is AGbxPlayerController.WwiseListener (+0x940),
fed from its component transform each Wwise frame, so the 2026.12.05e GetAudioListenerPosition override
never reached it and sound stayed body-relative. Fix: Experimental AudioWwiseListenerHead moves the
listener component to the tracked head on foot, restored to the camera otherwise.

Package = 2026.12.07 archives (downloaded from installer-1.1.6) with only the DLL swapped and
iniValues Experimental/AudioWwiseListenerHead = 1 added (stage.py). Versions 2026.12.07b-[dlss-]steam|
epic-preview. Sim trial-256-wwise-listener PASS (head 0/90/-90/0 -> Wwise front yaw equals head yaw,
body/camera unchanged, no REFUSED). Fixture exercise PASS for all four packages.

Published on installer-1.1.7 (latest): archives borderlands3-vr-{steam,epic}-20261207b[-nodlss].zip,
catalog.signed.json = catalog-1.1.59 (no DLSS), catalog-c2.signed.json = catalog-c2-1.1.60 (DLSS),
built from live 1.1.57 / 1.1.58 (Pre-Sequel and Wonderlands unchanged). Re-download SHA-256 match,
verify PASS, catalog hashes match archives. Release notes section prepended on installer-1.1.7.

Rollback: re-upload rollback-catalog-1.1.57 / rollback-catalog-c2-1.1.58 as catalog.signed.json /
catalog-c2.signed.json on installer-1.1.7 (or tell players AudioWwiseListenerHead=0).
