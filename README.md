## Guided installer in this source build

Choose a game, then select **Install mod** or **Download ZIP**.

- **Install mod** detects the game folder. **Quick Install** installs Basic VR. **Custom Install** lets you select the available add-ons and shows the resulting selection before installing. For Singularity, selecting Polish dubbing also enables Polish text for the movie tracks.
- **Download ZIP** only needs a save location. Singularity has **Basic VR** and **Full Offline**. Full Offline includes HD textures, the audio remaster, the VR HUD and the pinned tools needed to prepare them. Polish language packs are available through Custom Install.
- On the target PC, extract the whole ZIP and run **Prepare Manual Files.exe**. Select the compatible game folder and a separate output location. The tool prepares a `files` folder offline from your own game assets. Follow the generated `README-EN.md` before copying.
- **Maintenance and advanced options** opens the existing verification, repair, restore, catalog and log controls.

## November 23: installer 1.1.4 adds Everybody's Gone to the Rapture VR (preview)

Download the [latest full installer](https://github.com/trilex07/TrilexModInstaller/releases/latest/download/TrilexModInstaller-win-x64.zip). Rapture VR needs an NVIDIA GPU for foveation; PSVR2 Toolkit is optional; headset acceptance of this build is pending. See [installer 1.1.4](docs/releases/installer-1.1.4.md).

## November 16 Wonderlands patch

Download the [latest full installer](https://github.com/trilex07/TrilexModInstaller/releases/latest/download/TrilexModInstaller-win-x64.zip).
See [Steam changes, Epic selection and verification limits](docs/releases/wonderlands-patch-20261116.md).

# Trilex Mod Installer

Free fan-made Windows installer by **Trilex / trilex07** for **Singularity VR**, **The Darkness II VR** and **Tiny Tina’s Wonderlands VR**.

**[Download the latest installer for Windows](https://github.com/trilex07/TrilexModInstaller/releases/latest/download/TrilexModInstaller-win-x64.zip)** · **[VR controls for all three games](docs/VR-CONTROLS.md)**

Extract the whole ZIP and run `TrilexModInstaller.exe`. Select a game, choose its installed folder and options, then review and install. No Python or .NET installation is required. The executable is not Authenticode signed.

Controller guides: [Singularity VR](docs/VR-CONTROLS.md#singularity-vr) · [The Darkness II VR](docs/VR-CONTROLS.md#the-darkness-ii-vr) · [Tiny Tina’s Wonderlands VR](docs/VR-CONTROLS.md#tiny-tinas-wonderlands-vr).

![Installer interface](docs/screenshots/installer-en.png)

## Included features

- **Singularity VR:** accepted V7 runtime (`7AD356F8`), motion-controlled hands and TMD, physical reload resources, inner-wrist health/E99/item HUD, weapon-mounted ammo HUD, corrected muzzle VFX, HD weapon resources, native menus, Polish text/dubbing, local audio remaster, stereo engine-cutscene cinema, gaze weapon selection/NIS and damage haptics. Gaze requires a compatible headset/backend; Bink video remains mono.
- **The Darkness II VR:** VR runtime, native hand resources, menu changes, Polish text and optional HD textures. Existing voice modifications are preserved; this release does not supply a Darkness II dubbing pack.
- **Tiny Tina’s Wonderlands VR:** native x64 OpenXR runtime, stereo, tracked hands, controller aiming, support grip, wrist HUD, menu laser, rumble and optional PSVR2 Toolkit triggers/gaze. The graphics backend follows the selected runtime profile. Packages the current installed runtime/profile; this installer release has offline lifecycle checks, not new headset acceptance.
- **Manual installation:** select “Prepare files for manual installation”, choose your source game/options, review and choose an output folder. It creates ready-to-copy `files`, README-PL/EN, a manifest and checksums without modifying the game. Original-derived options require readable game sources. Repeat for each game you want to export.
- **Run the game:** uses Steam for a game folder matched to its installed Steam appmanifest. Disc/GOG/manual copies launch their reviewed EXE directly, from its own folder. The button label stays universal; the game's own launcher/DRM requirements still apply.
- English/Polish installer UI, signed catalogs, package hashes, per-game state, verified backups, repair, uninstall and interrupted-install recovery. User settings use three-way INI merging.

Singularity Polish dubbing and HD textures download from the configured Google Drive links only when selected. Both archives have signed size and SHA-256 pins. Darkness II HD textures download on selection and are converted locally against owned game caches; the bounded image-only source is mutable and the generated file hashes are recorded. No downloaded scripts are executed.

The complete installer bundle includes the other module archives and pinned UE Viewer, avoiding the earlier gildor.org download failure. The optional local audio codec may still need an internet download. Evidence JSON files are maintainer test records and are **not required** for installation. Separate release packages are for recovery/manual offline caching, not additional mandatory installs.

## Requirements and recovery

Windows x64, a legally owned compatible game, and the appropriate VC++ runtimes. The installer provides Microsoft links if needed. Choose the folder containing the game's EXE (Darkness II), Binaries and RvGame (Singularity), or OakGame (Wonderlands).

Unrecognized Singularity x86 executables can be tried after an explicit warning, default No. Consent binds the folder and EXE hash. Disc/GOG compatibility remains experimental; source, package and rollback integrity checks stay enabled. Send logs with the game edition/language if reconstruction fails. Do not replace the EXE or download evidence files.

Games must be closed during installation. Unrelated Steam apps, fpsVR and SteamVR do not count as the selected game. The installer never terminates applications. External file conflicts stop installation instead of silently replacing other mods.

Keep `%LOCALAPPDATA%/Trilex/ModInstaller/installations`: it contains original backups and transaction journals. Use **Restore / uninstall** or **Recover interrupted install** as appropriate. **Open local logs** opens local diagnostics; include those logs, game edition/language and the exact error in bug reports. No telemetry is sent.

## Verification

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
