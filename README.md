# Trilex Mod Installer

Free fan-made Windows installer by **Trilex / trilex07** for **Singularity VR**, **The Darkness II VR**, **Tiny Tina’s Wonderlands VR**, **Everybody’s Gone to the Rapture VR**, **Borderlands 3 VR** and **Borderlands: The Pre-Sequel VR** (preview).

**[Download the latest installer for Windows](https://github.com/trilex07/TrilexModInstaller/releases/latest/download/TrilexModInstaller-win-x64.zip)** · **[VR controls](docs/VR-CONTROLS.md)**

## Guided installation

Extract the whole ZIP and run `TrilexModInstaller.exe`. Choose a game, then select **Install mod** or **Download ZIP**. Use **Quick Install** for a fresh Basic VR setup, **Custom Install** to choose add-ons, or **Update mod** to keep the language and add-ons from an existing managed install. Some optional add-ons are downloaded when selected.

## Everybody's Gone to the Rapture VR update · December 8, 2026

Installer **1.1.12**, signed catalogs **1.1.93–1.1.96**. Select **Everybody's Gone to the Rapture VR → Update**.

- **Fixed:** in the Lizzie chapter (past the windmill, where the music starts) the left eye showed a blue/purple half-rendered picture while the right eye was normal.
- **DLAA (NVIDIA DLSS) is now included on every catalog channel**, no need to copy `nvngx_dlss.dll` yourself. Choose it in the VR panel under Anti-aliasing.
- Known: in that snow area the chapter title may show in the right eye only.

Confirmed in a headset at the reported spot. [Release notes](https://github.com/trilex07/TrilexModInstaller/releases/latest).

## Borderlands 3 VR update · December 9, 2026 (b)

Installer **1.1.12**, signed catalog **1.1.105** (DLSS catalogs **1.1.106–1.1.108**). Select **Borderlands 3 VR → Update** (Steam and Epic). The corner map is larger and sits closer to the centre of your view, and **VR Settings → Comfort → Map** now has **Position**, **Scale** and **Margin**.

## Borderlands 3 VR update · December 9, 2026

Installer **1.1.12**, signed catalog **1.1.97** (DLSS catalogs **1.1.98–1.1.100**). Select **Borderlands 3 VR → Update** (Steam and Epic). New: **VR Settings → Comfort → Map position** keeps the map on the wrist (default) or places it, with the mission text, in a corner of your view.

## Borderlands 3 VR update · December 7, 2026

Installer **1.1.12**, signed catalog **1.1.69** (DLSS catalogs **1.1.70–1.1.72**). Select **Borderlands 3 VR → Update**. Fixes from player reports:

- **New weapon controls** (update 2026-12-07d): tap B (Quest) / Circle (PS VR2) for the next weapon, hold it for the weapon wheel; crouch moved to the right stick down. The Controls page in VR Settings shows the new layout.
- **Sound follows your head** (update 2026-12-07b): the game's audio listener now turns with your head on foot, so sounds no longer seem to come from behind after you turn your head.
- **Empty gun:** with manual reloading on, hold the trigger on an empty gun for about half a second and the reload finishes by itself.
- **Backpack and pause on Meta Quest:** tap the left Menu button for the ECHO menu (inventory, skills, map), hold it for pause.
- **View and walking direction drifting apart:** recenter now fully resets the direction, a lasting mismatch is repaired automatically, and the view recenters when you put the headset back on.
- **DLSS message:** says why DLSS is unavailable instead of "not compiled".

Checked in the OpenXR simulator; headset testing is by players. [Release notes](https://github.com/trilex07/TrilexModInstaller/releases/tag/installer-1.1.12) · [Borderlands 3 VR controls](docs/VR-CONTROLS.md#borderlands-3-vr).

## Borderlands: The Pre-Sequel VR (preview) · December 7, 2026

New in installer **1.1.7**: a native stereo mod with 6DoF head tracking, motion-controller aiming with two-handed grip, floating and wrist HUD, laser-pointer menus, 3D cinema cutscenes and vehicles. Needs the Steam version and the Microsoft Visual C++ x86 runtime. Preview: most headset testing is from the early game. [Details and first-start steps](https://github.com/trilex07/TrilexModInstaller/releases/tag/installer-1.1.7).

## Rapture VR frame-generation update · November 30, 2026

The Rapture VR preview now ships the E090 runtime built from commit `6cb0e99` with the newer HSFG/TXFG integration at `dca24c1`. It adds adaptive GPU-budget planning, refresh-rate-aware scheduling, improved Auto/native-first display-rate selection, safer thin-geometry handling and the latest public frame-generation fixes. (Since December 8 the NVIDIA DLSS runtime is included for DLAA.)

The installer also keeps the optional PSVR2 Toolkit `v1.0.0-experimental-4`, UnitySetup `v1.1.0` and the per-user CAPI clients. Offline verification passed; physical Rapture headset acceptance is still pending. [Technical evidence and exact hashes](docs/releases/rapture-preview-20261130.md).

## The Darkness II VR update · November 28, 2026

Installer **1.1.5**, signed catalog **1.1.33**, fixes the warehouse ladder dismount, weapon aiming, off-axis tentacle grabs, and fog and shadow alignment in the Villa.

Throw assist steers props toward the eligible enemy nearest your aim. If there's no target, the prop follows the hand motion. Camera shake is disabled for firing and damage. Firing sends a pulse to the firing controller, and damage sends a pulse to both.

These changes were verified in the OpenXR simulator. Physical controller vibration remains to be checked. The updated installer preserves both edited Darkness II INI files when you keep the same language selection.

The full bundle also includes the current Rapture VR preview and Borderlands 3 VR packages for Steam and Epic Games Store. [Release notes for all included updates](https://github.com/trilex07/TrilexModInstaller/releases/tag/installer-1.1.5).

[Download the guided installer with the Darkness II VR update](https://github.com/trilex07/TrilexModInstaller/releases/latest/download/TrilexModInstaller-win-x64.zip)

No Python or .NET installation is required. The executable is not Authenticode signed.

Controller guides: [Singularity VR](docs/VR-CONTROLS.md#singularity-vr) · [The Darkness II VR](docs/VR-CONTROLS.md#the-darkness-ii-vr) · [Tiny Tina’s Wonderlands VR](docs/VR-CONTROLS.md#tiny-tinas-wonderlands-vr) · [Borderlands 3 VR](docs/VR-CONTROLS.md#borderlands-3-vr).

![Installer interface](docs/screenshots/installer-en.png)

## Included features

- **Singularity VR:** accepted V7 runtime (`7AD356F8`), motion-controlled hands and TMD, physical reload resources, inner-wrist health/E99/item HUD, weapon-mounted ammo HUD, corrected muzzle VFX, HD weapon resources, native menus, Polish text/dubbing, local audio remaster, stereo engine-cutscene cinema, gaze weapon selection/NIS and damage haptics. Gaze requires a compatible headset/backend; Bink video remains mono.
- **The Darkness II VR:** VR runtime, native hand resources, menu changes, Polish text and optional HD textures. Existing voice modifications are preserved; this release does not supply a Darkness II dubbing pack.
- **Tiny Tina’s Wonderlands VR:** native x64 OpenXR runtime, stereo, tracked hands, controller aiming, support grip, wrist HUD, menu laser, rumble and optional PSVR2 Toolkit triggers/gaze. The graphics backend follows the selected runtime profile. Packages the current installed runtime/profile; this installer release has offline lifecycle checks, not new headset acceptance.
- **Everybody’s Gone to the Rapture VR (preview).** Includes the E090 runtime with adaptive, refresh-rate-aware HSFG/TXFG frame-generation fixes. The stereo flat-screen menu, 16:9 videos and wider subtitles were checked in the OpenXR simulator. Physical headset verification is pending.
- **Borderlands 3 VR:** native OpenXR stereo, tracked hands and aiming, physical (manual) reloading per manufacturer, shoulder weapon switch, belt grenades, R3 wheels, wrist HUD, Hybrid Stereo Frame Generation (HSFG), foveated rendering on NVIDIA and DLSS/DLAA on RTX cards (installer 1.1.6+). Steam is simulator-checked; the Epic Games Store build is a preview with installer checks completed and gameplay testing pending.
- **Borderlands: The Pre-Sequel VR (preview, installer 1.1.7):** standalone D3D9 + OpenXR mod with stereo, 6DoF, motion-controller aiming, HUD panels, cinema cutscenes, vehicles, NIS sharpening and optional PS VR2 adaptive triggers. Steam version only.
- **Manual installation:** select “Prepare files for manual installation”, choose your source game/options, review and choose an output folder. It creates ready-to-copy `files`, README-PL/EN, a manifest and checksums without modifying the game. Original-derived options require readable game sources. Repeat for each game you want to export.
- **Run the game:** uses Steam for a game folder matched to its installed Steam appmanifest. Disc/GOG/manual copies launch their reviewed EXE directly, from its own folder. The button label stays universal; the game's own launcher/DRM requirements still apply.
- English/Polish installer UI, signed catalogs, package hashes, per-game state, verified backups, repair, uninstall and interrupted-install recovery. User settings use three-way INI merging.

Singularity Polish dubbing and HD textures download from the configured Google Drive links only when selected. Both archives have signed size and SHA-256 pins. Darkness II HD textures download on selection and are converted locally against owned game caches; the bounded image-only source is mutable and the generated file hashes are recorded. No downloaded scripts are executed.

The complete installer bundle includes the other module archives and pinned UE Viewer, avoiding the earlier gildor.org download failure. The optional local audio codec may still need an internet download. Evidence JSON files are maintainer test records and are **not required** for installation. Separate release packages are for recovery/manual offline caching, not additional mandatory installs.

## Requirements and recovery

Windows x64, a legally owned compatible game, and the appropriate VC++ runtimes. The installer provides Microsoft links if needed. Choose the game's installation root. Look for `DarknessII.exe` in The Darkness II, `Binaries` and `RvGame` in Singularity, `OakGame` in Wonderlands or Borderlands 3, or `Bin64/Rapture_Release.exe` in Rapture.

Unrecognized Singularity x86 executables can be tried after an explicit warning, default No. Consent binds the folder and EXE hash. Disc/GOG compatibility remains experimental; source, package and rollback integrity checks stay enabled. Send logs with the game edition/language if reconstruction fails. Do not replace the EXE or download evidence files.

Games must be closed during installation. Unrelated Steam apps, fpsVR and SteamVR do not count as the selected game. The installer never terminates applications. External file conflicts stop installation instead of silently replacing other mods.

Keep `%LOCALAPPDATA%/Trilex/ModInstaller/installations`: it contains original backups and transaction journals. Use **Restore / uninstall** or **Recover interrupted install** as appropriate. **Open local logs** opens local diagnostics; include those logs, game edition/language and the exact error in bug reports. No telemetry is sent.

## Verification

See [the November 16 Wonderlands patch](docs/releases/wonderlands-patch-20261116.md) for Steam changes, Epic selection and verification limits.

See [1.0.9 evidence and limits](docs/releases/installer-1.0.9.md). Offline, actual installation, gameplay and physical headset acceptance are separate evidence levels. No new FPS or exhaustive HMD compatibility claim is made.

## Build

Requires .NET SDK 10, Visual Studio C++ tools and pinned build dependencies:

```powershell
./scripts/build.ps1 -Publish
```

The default source bootstrap is separate from the reviewed release catalog. Release preparation uses `scripts/prepare-1.0.9.py`, publisher signing and `scripts/assemble-1.0.9.ps1`; private generation inputs and signing keys are never committed.

- `src/Trilex.Installer.Core`: catalogs, adapters, downloads, reconstruction and transactions.
- `src/Trilex.Installer.Desktop`: WPF app and process guard.
- `src/Trilex.Installer.Tools`: signing, verification and controlled installation fixtures.
- `tests`, `tools`, `scripts`: regression tests, fixed asset workers and packaging.
- `catalog/trusted-publisher.pem`: public catalog trust pin.

Code is MIT; branding, games, voices, artwork and external dependencies retain their separate ownership and terms. Fan publishing does not establish third-party permissions. See [distribution notice](docs/DISTRIBUTION-NOTICE.md), [publisher decision](docs/distribution/FIRST-EDITION.md) and [third-party notices](THIRD-PARTY-NOTICES.md). No commercial game EXE is included.
