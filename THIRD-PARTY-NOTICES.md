# Ownership and notices

- Installer C#/scripts authored for Trilex: MIT, see LICENSE.
- Supplied Trilex logos, icons and mockup kit: user-provided design references. Separate branding ownership; not licensed under the source MIT grant. No commercial game screenshot/cover is used in the application. Keep design-kit attribution/provenance when reusing references.
- .NET/WPF runtime: Microsoft and .NET contributors, upstream MIT and included runtime notices. Self-contained distribution must retain generated notices.
- Singularity, The Darkness II, Tiny Tina’s Wonderlands, their game assets, voice recordings, textures and trademarks belong to their respective owners. Ownership of the game is required. No distribution permission is inferred from the mod or local runtime acceptance.
- Release packages carry separately attributed VR components. SingularityVR, OpenXR, NVIDIA NIS and dependency notices accompany the runtime and portable license directory. Their license terms remain separate from the installer MIT license.
- Voice-model or generated-audio licenses, voice likeness permissions and derivative texture rights are not established by this installer. The first-edition signed catalog distinguishes verified component licenses from Trilex's explicit fan-mod publishing decision; unverified rights remain marked false and are disclosed before installation. See docs/distribution/FIRST-EDITION.md.

No extracted PSK/DDS/audio, full commercial cooked package or publisher private key belongs in this source repository. The separate first-edition payload includes authored files and local reconstruction instructions; replacement dubbing literals are acknowledged as replacement media, not disguised as license-free metadata.

## PSVR2 per-user clients

The bundled x64 CAPI loader is from Bnuuy Solutions PSVR2Toolkit
v1.0.0-experimental-4 (MIT; the Windows CAPI archive is byte-identical to
experimental-3). The same installer includes the unmodified upstream packages
PSVR2TK-win64-Windows.zip (v1.0.0-experimental-4) and
PSVR2Toolkit.UnitySetup-Windows.zip (v1.1.0, eye calibration). The toolkit
LICENSE file is MIT. Its README also says the toolkit is free and intended for
non-commercial use, and that eye-tracking data must not be used commercially.
UnitySetup is the author's published binary; that repository has no LICENSE file.
No Sony proprietary DLL is bundled. The Darkness2VR x64 helper is source-built from
the Trilex/letsgosportsteam runtime (MIT), including KHARVOX-derived interop
(Copyright 2026 CactusVRStudios, MIT). Full notices and license grant accompany
the per-user clients and portable bundle.

## Bundled standalone UE3 decoder

The embedded `Trilex.Ue3Decode.exe` helper is GPL-2.0-or-later, including miniLZO attribution by Markus F. X. J. Oberhumer and upstream decoder attribution to letsgosportsteam. It runs as a separate process; no decoder object code is linked into the MIT application or VR runtime. Full license and corresponding source, including the bounded wrapper and build script, accompany portable releases under `licenses/ue3decode-corresponding-source`. From that directory run `powershell -File scripts/build-decoder.ps1` with Visual Studio C++ tools installed. No proprietary assets are needed to rebuild it.

## Frozen local image worker

`Trilex.AssetWorker.exe` includes Python (PSF license), NumPy and bundled numerical-runtime notices, Pillow (HPND and bundled library notices), and the PyInstaller bootloader (GPL with its distribution exception). Portable releases retain full collected license trees under `licenses/asset-worker`. The DDS helper originates in SingularityVR, copyright 2026 letsgosportsteam, MIT; preserve the upstream MIT grant. The image worker runs only fixed local image operations and contains no commercial image data. Python is bundled; no player-side Python installation is required.

## Local Centurion exporter

UE Viewer, copyright 2022 Konstantin Nosov, identifies MIT in its upstream archive.
SDL2 2.0.10 is copyright 1997-2019 Sam Lantinga, zlib license. These binaries are
included unchanged in the complete bundle as the pinned upstream archive.
Upstream LICENSE.txt/readme.txt and the SDL2 zlib notice accompany the bundle
and remain in the local tool cache. The installer EXE does not embed the exporter. See `docs/distribution/UEVIEWER.md`
for exact archive and executable pins. These tools do not
grant distribution rights to original game models or animations.

## Optional local audio codec
FFmpeg is obtained separately from the pinned Gyan upstream build only when the
local audio module is selected. It is GPLv3, not covered by this project's MIT
license. Its upstream LICENSE, README and source notice remain in the tool cache.
The native DSP/Vorbis allocation algorithms adapted from SingularityVR retain
that project's MIT attribution in third_party/SingularityVR-MIT.txt. Audio source
recordings and voice model weights are not bundled by the local-audio module.
The separately selected Polish dubbing module contains replacement voice data in
its reconstruction instructions, with the publisher-review notice described above.

## Darkness II local texture converter

The separate worker uses Python, NumPy, Pillow and the PyInstaller bootloader. Their collected license trees are under `licenses/darkness-textures`. QuickBMS 0.12.0 is GPLv2; its unchanged binary runs as a subprocess. Its notice, BMS format script and matching full source archive (`quickbms-src-0.12.0.zip`) accompany that directory, together with worker Python source and build scripts. The optional downloaded texture source contains only bounded PNG images. Original caches are read locally and backed up before replacement. No rights in game assets or third-party artwork are granted by the installer MIT license.

## Tiny Tina’s Wonderlands VR

Original Trilex native proxy (MIT), MinHook (BSD-2-Clause), OpenXR loader (Apache-2.0) and optional external PSVR2 Toolkit interop (MIT). Matching notices travel inside the runtime module and under licenses/wonderlands in the portable bundle. No Unreal Engine, UEVR or commercial game code/assets are bundled. The installer can copy the included Toolkit driver into the PlayStation VR2 App and leaves the Sony original beside it.

## Borderlands 3 VR: NVIDIA DLSS runtime

Installer 1.1.6 lets the Borderlands 3 VR module place NVIDIA DLSS (`nvngx_dlss.dll`, from the NVIDIA DLSS SDK) in `OakGame/Binaries/Win64/BL3VR/`, beside the mod proxy, with the NVIDIA RTX SDKs license as `LICENSE-NVIDIA-RTX-SDK.txt`. It is redistributed as part of the mod under section 1(c) of that license and is not covered by this project's MIT license. NVIDIA, GeForce RTX and DLSS are trademarks of NVIDIA Corporation.

## Martha Is Dead VR

The Steam preview includes the MarthaVR x64 proxy (MIT), MinHook and the Khronos OpenXR loader (Apache 2.0) under the private filename mvr_openxr_loader.dll. The module installs their notices in MID/Binaries/Win64/MarthaVR. DLAA uses the NVIDIA plugin already supplied with the game. The module contains no game files or NVIDIA runtime binaries.

## Crisol VR

The Steam preview includes the CrisolVR x64 proxy with its launcher programs, the Khronos OpenXR loader (Apache 2.0), code written against the OpenVR header (BSD-3-Clause) and an upscaler that follows AMD FidelityFX Super Resolution 1 (MIT). The module installs their notices in CrisolVR. It contains no game files and no NVIDIA runtime binaries.

## Killing Floor 3 VR

The Steam preview includes the KF3VR x64 mod with its launcher and headset check, the Khronos OpenXR loader (Apache 2.0) and an upscaler that follows AMD FidelityFX Super Resolution 1 (MIT). The module installs their notices in KF3VR. It contains no game files, no anti-cheat files and no NVIDIA runtime binaries.
