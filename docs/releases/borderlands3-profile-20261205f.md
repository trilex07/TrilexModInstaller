# Borderlands 3 VR 2026.12.05f: shipped profile cleanup

Integration commit dca5e53 (Steam DLL E64F6923…, Epic DLL E50E0435…, ctest 138/138, Epic layout
audit 1539 PASS). Owner decision: "diagnostic flags: we don't want them"; frame generation as the
owner's own setup marked Recommended; foveated rendering on.

Profile changes against 05e: ObserveVehicleSeats/Input/Actions 1→0 and ObserveXrStartupTrace 1→0
(pure logging), XrOptProfile 3→0. Kept on purpose: ObservePresent/ObserveResources/ObserveContextCommand,
ProbeXr*, ObserveStereo*, ObserveAimViewPoint (despite the names, they install the render/XR pipeline),
ObserveNativeAutoReload (gates the Trial* reload features) and ObserveManualReloadInput (required by
TrialNativeEmptyUse/PoolStep/BoxMagFill). The installer's three-way INI merge flips the values only
where the player still has the 05e default.

DLL: VR Settings "Recommended" now applies HSFG (Auto), M10, M12, 48 px lens guard and DFR instead of
turning frame generation off; the XR-fallback focus watcher no longer depends on an observer flag.
Foveation uses NVAPI; without nvapi64.dll it disables itself (AMD/Intel safe).

Sim trial-254: boot to the VR menu with the exact shipped profile; gameplay pass (R3 hold/double-click,
shoulder swaps, audio head yaw, reload) with ObserveXrStartupTrace=1 only so logs land in the sim dir.

Published on installer-1.1.6: catalog.signed.json = catalog-1.1.49.signed.json (2026.12.05f-*, no DLSS),
catalog-c2.signed.json = 1.1.50 (2026.12.05f-dlss-*). Verified after download; fixture exercise PASS.
Rollback: re-upload catalog-1.1.47 / c2-1.1.48 from borderlands3-audio-20261205e.
