"""Stage the Trepang2VR module for TrilexModInstaller 1.1.8.

Run from the installer repository root, then pack:
  python -I docs/releases/trepang2-20261207/stage.py
  dotnet run --project src/Trilex.Installer.Tools -c Release -- pack \
    artifacts/trepang2-20261207/module.json artifacts/trepang2-20261207/stage \
    artifacts/trepang2-20261207/trepang2-vr-core-20261207.zip
"""
import hashlib
import json
import shutil
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
MOD = Path(r"D:\projekty\trepang2-overnight")
TXFG = Path(r"D:\projekty\txfg-m10-impl-b6fe")
OUT = ROOT / "artifacts" / "trepang2-20261207"
STAGE = OUT / "stage"
RT = STAGE / "runtime"
RELEASE = "installer-1.1.8"
PACKAGE = "trepang2-vr-core-20261207.zip"
VERSION = "0.1.0-20261207"
# Steam build the mod was developed and played on.
EXE_SHA256 = "3F94649F7EBE0168E793523C15FA54A8BBD75CC4D9DFAD6274E6AFB6B75ACF45"

INPUTS = {
    "xinput1_3.dll": (
        MOD / "build/Release/xinput1_3.dll",
        "E7D34CB415432C4BB864A49F042EEC7CC481109CB367206BDB202451E41EE7C6",
    ),
    "openxr_loader.dll": (
        Path(r"C:\Users\Trilex\openxr-sdk\x64\bin\openxr_loader.dll"),
        "66946EA6E9CC2649E299EC412521C5EAFE56C635D05055097FE4DB81E11932DF",
    ),
    "nvngx_dlss.dll": (
        Path(r"C:\Users\Trilex\Tiny Tina VR\tools-local\dlss-sdk\lib\Windows_x86_64\rel\nvngx_dlss.dll"),
        "D00B5B0AB29C3CA101B70C3A5ECB3A01B7EF33766A3383A28A18623083E6123E",
    ),
    "LICENSE-OpenXR.txt": (
        Path(r"C:\Users\Trilex\openxr-sdk\share\doc\openxr\LICENSE"),
        "3DDF9BE5C28FE27DAD143A5DC76EEA25222AD1DD68934A047064E56ED2FA40C5",
    ),
    "LICENSE-MinHook.txt": (
        MOD / "third_party/minhook/LICENSE.txt",
        "4F21F857550D7BE854DA6EA5F2DA4E6775CA4E3FBB535E4F3D961C47D0BF3335",
    ),
    "LICENSE-NVIDIA-RTX-SDK.txt": (
        Path(r"C:\Users\Trilex\Tiny Tina VR\tools-local\dlss-sdk\LICENSE.txt"),
        "3027F23CA5A46DD9CB8183FBD522983A86F64D7DAAC5982912BF9F214671F294",
    ),
    "THIRD-PARTY-PSVR2.txt": (
        ROOT / "artifacts/psvr2-client-runtime/THIRD-PARTY-PSVR2.txt",
        "67E1A5E3C05A79D6076A09CE56B03A5FCD234659E4E32077ABB7D3A72C2F5DD6",
    ),
}

MIT = """MIT License

Copyright (c) 2026 Trilex / trilex07

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.

Trepang2VR is a fan VR modification. It contains no game binaries or game assets;
"Trepang2" belongs to Trepang Studios / Team17.
"""

README = r"""Trepang2VR - Trepang2 in VR (preview, 2026-12-07)

REQUIREMENTS
- Trepang2 on Steam (x64, Unreal Engine 4.27)
- A PC VR headset with SteamVR / OpenXR
- DirectX 12 (-dx12 in Steam launch options, or launch via Trilex Mod Installer)
- NVIDIA RTX GPU recommended (for bundled DLSS 4.5 / DLAA + DX12 Tier 2 VRS)

FIRST START
1. Install with Trilex Mod Installer.
2. Start SteamVR.
3. Add -dx12 to Trepang2 Steam Launch Options (or click "Run the game" in the installer).

FEATURES (PREVIEW)
- Native UE4.27 same-frame stereo rendering with 6DoF tracking & head-turn stabilization
- Motion-controller aiming with natural arm IK, two-handed grip and independent left hand
- Hand-ray interaction & weapon laser / world crosshair aligned to your controller
- Tactile wrist HUD on the left watch face (compass, HP/armor/focus/cloak, ammo, objective arrow)
- Peripheral damage/cloak/focus vignette (replacing screen-space color washes)
- Bundled DLSS 4.5 (Quality/Balanced/Perf/DLAA) + TXRFG frame generation (DX12)
- Eye-tracked foveated VRS and adaptive triggers via optional PSVR2 Toolkit

CONTROLS (VR controllers mapped to XInput gamepad)
  Left stick              move               (click: sprint)
  Right stick left/right  turn
  Right trigger (R2)      fire               (left hand = second gun when dual-wielding)
  Right grip / R1         aim / melee
  Left trigger (L2)       cloak
  Left grip / L1          focus (slow-motion) / grab
  A / X / B / Y           jump / reload & interact / crouch-slide / switch weapon
  Hold Triangle / Y       pause / close pause menu (hold 1 s: VR Settings panel)
  L3 + R3 (or F9)         recenter view

PREVIEW LIMITS
- Active mission objective arrow on the wrist HUD is verified in offline unit tests and
  reflection checks on simulator; in-mission progression with active waypoints needs L4 playtest.
- Gameplay comfort, wrist HUD, vignette, and hand-ray interaction were recently updated;
  test and tune DLSS/TXRFG options live in VR Settings -> Graphics if needed.

PROBLEMS
  Log: CPPFPS\Binaries\Win64\Trepang2VR.log

UNINSTALL
  Use Trilex Mod Installer. It removes the mod cleanly and leaves the game directory clean.

CREDITS
  OpenXR loader (Khronos, Apache-2.0), MinHook (BSD), NVIDIA DLSS SDK (RTX SDK license),
  trilex-xr-framegen with AMD FSR 1 algorithm (MIT), PSVR2 Toolkit (Bnuuy Solutions, MIT).
"""


def sha256(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest().upper()


def write(name: str, text: str) -> None:
    (RT / name).write_text(text, encoding="utf-8", newline="\r\n")


def main() -> None:
    if STAGE.exists():
        shutil.rmtree(STAGE)
    RT.mkdir(parents=True)
    for name, (source, expected) in INPUTS.items():
        actual = sha256(source)
        assert actual == expected, f"{name}: {actual} != {expected}"
        shutil.copyfile(source, RT / name)

    write("README-Trepang2VR.txt", README)
    write("LICENSE-Trepang2VR.txt", MIT)
    notices = (TXFG / "THIRD_PARTY_NOTICES.md").read_text(encoding="utf-8")
    amd = notices[notices.index("```") + 3:notices.rindex("```")].strip("\n")
    write(
        "LICENSE-TXFG.txt",
        "trilex-xr-framegen\n\n"
        + (TXFG / "LICENSE").read_text(encoding="utf-8")
        + "\nAMD FidelityFX SDK notice (FSR 1 algorithm)\n\n"
        + amd
        + "\n",
    )

    files = []

    def add(target: str, name: str, ownership: str) -> None:
        files.append({
            "path": target,
            "entry": "runtime/" + name,
            "sha256": sha256(RT / name),
            "kind": "copy",
            "ownership": ownership,
        })

    bin_dir = "CPPFPS/Binaries/Win64/"
    support = bin_dir + "Trepang2VR/"
    add(bin_dir + "xinput1_3.dll", "xinput1_3.dll", "mod-authored")
    add(bin_dir + "openxr_loader.dll", "openxr_loader.dll", "licensed")
    add(bin_dir + "nvngx_dlss.dll", "nvngx_dlss.dll", "licensed")
    add(support + "README-Trepang2VR.txt", "README-Trepang2VR.txt", "mod-authored")
    add(support + "LICENSE-Trepang2VR.txt", "LICENSE-Trepang2VR.txt", "mod-authored")
    for name in (
        "LICENSE-OpenXR.txt",
        "LICENSE-MinHook.txt",
        "LICENSE-NVIDIA-RTX-SDK.txt",
        "LICENSE-TXFG.txt",
        "THIRD-PARTY-PSVR2.txt",
    ):
        add(support + name, name, "licensed")

    values = json.loads((HERE / "inivalues.json").read_text(encoding="utf-8"))
    files.append({
        "path": bin_dir + "Trepang2VR.ini",
        "entry": "",
        "sha256": "",
        "kind": "ini",
        "ownership": "mod-authored",
        "iniValues": values,
    })

    module = {
        "id": "vr-core",
        "labels": {
            "en": "Native stereo VR, motion controls, wrist HUD, DLSS 4.5 + TXRFG",
            "pl": "Natywne VR stereo, kontrolery ruchu, HUD na nadgarstku, DLSS 4.5 + TXRFG",
        },
        "version": VERSION,
        "state": "stable",
        "required": True,
        "dependencies": [],
        "downloadBytes": 0,
        "downloadUrl": f"https://github.com/trilex07/TrilexModInstaller/releases/download/{RELEASE}/{PACKAGE}",
        "archiveSha256": "",
        "expandedBytes": 0,
        "rightsVerified": True,
        "rightsEvidence": "Original Trilex runtime (MIT); OpenXR loader, MinHook, TXFG with FSR 1, and PSVR2 notices included; NVIDIA DLSS 310.9 runtime redistributed under the NVIDIA RTX SDKs license with NVIDIA license text included; no game binaries or assets.",
        "files": files,
        "reason": "",
    }
    game = {
        "id": "trepang2",
        "name": "Trepang2 VR",
        "state": "preview",
        "adapter": "Trepang2GameAdapter",
        "steamAppId": "1164940",
        "executable": bin_dir + "CPPFPS-Win64-Shipping.exe",
        "exeSha256": [EXE_SHA256],
        "modules": [],
    }
    (OUT / "module.json").write_text(json.dumps(module, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    (OUT / "game.json").write_text(json.dumps(game, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"staged {len(files)} files, {len(values)} profile values")


if __name__ == "__main__":
    main()
