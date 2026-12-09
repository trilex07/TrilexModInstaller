## Release state (2026-12-07)

- Latest release `installer-1.1.12` (source branch `codex/installer-1.1.12-catalog-fetch`) has four
  catalog channels: `catalog.signed.json` 1.1.105, `catalog-c2` 1.1.106,
  `catalog-c3` 1.1.107, `catalog-c4` 1.1.108 (Borderlands 3 VR 2026.12.09b). A catalog change must update all four. Build the next ones from
  the live files, number them above the highest live version, and check which release is Latest again
  right before uploading.
- Every installer release must include a signed `installer-update.signed.json` (self-update, see
  `docs/releases/installer-1.1.10.md` on that branch).
- Mod source branches with the mission objective arrow (build next mod packages from these):
  Borderlands3VR `codex/hud-map-position-20261209`; TinyTinaWonderlandsVR
  `codex/mission-arrow-20261207` (Steam) and `codex/mission-arrow-epic-20261207` (Epic).
- Records: `docs/releases/mission-arrow-20261207c.md` and `mission-arrow-epic-20261207.md` on
  branch `codex/installer-1.1.6b-bl3-dlss`.

<!-- trilex-toolkit:start -->
## Shared Trilex agent toolkit

Use the version and profile in .trilex-agents.json. Search and summarize locally first,
reuse confirmed findings and load only task-relevant skills and tools. When the toolkit
is installed, run doctor.ps1 -ProjectRoot <checkout> to locate that checkout's skills.
For setup, updates and rollback, follow the central toolkit's README:
https://github.com/trilex07/trilexAgents

Only authorized MAIN with the project lab lease may attach to or modify the actual
Steam game installation. SIDE works from source, captures, dumps or isolated environments.
Use the toolkit handoff format and work on dedicated branches.
<!-- trilex-toolkit:end -->
