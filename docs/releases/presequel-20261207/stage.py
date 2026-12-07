"""Stage the PreSequelVR module for TrilexModInstaller 1.1.7.

Run from the installer repository root, then pack:
  python -I docs/releases/presequel-20261207/stage.py
  dotnet run --project src/Trilex.Installer.Tools -c Release -- pack \
    artifacts/presequel-20261207/module.json artifacts/presequel-20261207/stage \
    artifacts/presequel-20261207/presequel-vr-core-20261207.zip
inivalues.json is the profile the player runs, without the four per-PC OpenXR values
(the installer generates those).
"""
import hashlib
import json
import shutil
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
MOD = Path(r"D:\projekty\presequel-txrfg-m11")
TXFG = Path(r"D:\projekty\txfg-x86-d5f6df8")
OUT = ROOT / "artifacts" / "presequel-20261207"
STAGE = OUT / "stage"
RT = STAGE / "runtime"
RELEASE = "installer-1.1.7"
PACKAGE = "presequel-vr-core-20261207.zip"
VERSION = "0.1.0-20261207"
# Must equal PreSequelRuntime.OwnershipId in the installer.
OWNERSHIP_ID = "6f2b8c1e4a9d4f07b3c5e8a1d2f40b76"
# Steam build the mod was developed and played on.
EXE_SHA256 = "1AC8061353E6DAEB59029D3FEB1A56E2FCBED0F8F5FEACE3A185F716F82D0DF7"

INPUTS = {
    "d3d9.dll": (MOD / "build-m11/Release/d3d9.dll",
                 "84EFE2ED6D53F9EF87D6A38EF7E54BE2D25818413C0B98EC16CA40FC2745CE10"),
    "openxr_loader.dll": (Path(r"C:\Users\Trilex\vr-mods\dependencies\openxr-local\native\Win32\release\bin\openxr_loader.dll"),
                          "98B21D279402E84B95014D4F86259EFA75F3A015A715F71811150122D318C3F7"),
    "LICENSE-OpenXR.txt": (Path(r"C:\Users\Trilex\vr-mods\TrilexModInstaller\artifacts\installer-1.1.0-gaze-20261109\bundle\licenses\wonderlands\LICENSE-OpenXR.txt"),
                           "3DDF9BE5C28FE27DAD143A5DC76EEA25222AD1DD68934A047064E56ED2FA40C5"),
    "LICENSE-MinHook.txt": (MOD / "third_party/minhook/LICENSE.txt",
                            "D5C2224982B0B95A16B098A561335FA93F3EAF4D0AA964B7843EDB986DF78DC8"),
    "LICENSE-NIS.txt": (MOD / "third_party/nis/licence.txt",
                        "ADB7CD028AF85536A01E118E37FE3C648DF2C66F125AC6E397B862E65C050CC5"),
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

PreSequelVR is a fan VR modification. It contains no game binaries or game assets;
"Borderlands: The Pre-Sequel" belongs to its owners.
"""

README = r"""PreSequelVR - Borderlands: The Pre-Sequel in VR (preview, 2026-12-07)

REQUIREMENTS
- Borderlands: The Pre-Sequel on Steam
- A PC VR headset with SteamVR (the mod uses SteamVR's 32-bit OpenXR runtime)
- Microsoft Visual C++ v14 x86 runtime
- A strong GPU: the game renders both eyes at 5008x2816
- Do not run the game as administrator. A third-party OpenXR API layer registered
  for 32-bit programs keeps VR off.

FIRST START
1. Start the game once without the mod, then close it (this creates its config files).
2. Install with Trilex Mod Installer.
3. Start SteamVR, then press Play in Steam.
4. If the 2K launcher asks to save settings, answer No.

CONTROLS (VR controllers act as a gamepad; names follow PS VR2 Sense)
  Left stick              move               (click: sprint)
  Right stick left/right  turn               (look up/down with your head)
  Right stick click       melee
  R2                      fire (aimed with the right controller)
  R1                      aim down sights
  L2                      action skill
  L1                      grenade
  Right lower button      jump (double jump / slam with an Oz kit)
  Right upper button      crouch
  Left lower button       reload; hold = use, pick up, enter a vehicle
  Left upper button       switch weapon
  Right stick held up     pause
  Right stick held down   inventory and map
  Left menu button        pause; hold 1 s = VR settings panel
  Both stick clicks       recenter
  Left hand on the front of the gun = two-handed aiming
  Menus: point the right controller (laser) and pull R2, or use the stick with the face buttons
  Keyboard: F9 switches the flat cinema screen on/off, F8 recenters it

VEHICLES
  Camera (first or third person) and steering (virtual wheel or stick) are in VR settings.
  Wheel: grab it with L1/R1 and turn; left stick = gas and brake.
  R2/L2 = fire and boost, A = handbrake, B = switch seat, X = exit.

PS VR2 ADAPTIVE TRIGGERS (optional)
  Install the PSVR2 Toolkit and the PSVR2 clients from the installer.

PREVIEW LIMITS
- Vehicles, the newest health/XP HUD placement and the planet light-shaft fix were
  checked in an OpenXR simulator only, not yet on a headset.
- The optional DLAA helper is not part of this package; leave DLAA off.

PROBLEMS
  Log: Binaries\Win32\PreSequelVR-observer.log in the game folder.

UNINSTALL
  Use Trilex Mod Installer. It removes the mod and restores the previous game settings.

CREDITS
  OpenXR loader (Khronos, Apache-2.0), MinHook (BSD), NVIDIA Image Scaling (MIT),
  trilex-xr-framegen with AMD FSR 1 algorithm (MIT), PSVR2 Toolkit (Bnuuy Solutions, MIT),
  trigger bridge adapted from KHARVOX (CactusVRStudios, MIT). DLSS helper protocol design
  adapted from Dishonored-VR and the BioShock VR DLSS community fork (MIT).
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
        assert sha256(source) == expected, f"{name}: {sha256(source)} != {expected}"
        shutil.copyfile(source, RT / name)

    write("README-PreSequelVR.txt", README)
    write("LICENSE-PreSequelVR.txt", MIT)
    notices = (TXFG / "THIRD_PARTY_NOTICES.md").read_text(encoding="utf-8")
    amd = notices[notices.index("```") + 3:notices.rindex("```")].strip("\n")
    write("LICENSE-TXFG.txt", "trilex-xr-framegen\n\n" + (TXFG / "LICENSE").read_text(encoding="utf-8") +
          "\nAMD FidelityFX SDK notice (FSR 1 algorithm)\n\n" + amd + "\n")
    psvr2 = (MOD / "THIRD-PARTY-PSVR2.md").read_text(encoding="utf-8")
    # The source note lost the backslashes of this path.
    psvr2 = psvr2.replace("%LOCALAPPDATA%PreSequelVRuntimepsvr2", "%LOCALAPPDATA%\\PreSequelVR\\runtime\\psvr2")
    write("THIRD-PARTY-PSVR2.txt", psvr2)
    # Exactly the 32 characters, no newline: the mod compares the whole file.
    (RT / "xr-owner.txt").write_bytes(OWNERSHIP_ID.encode("ascii"))

    files = []

    def add(target: str, name: str, ownership: str) -> None:
        files.append({"path": target, "entry": "runtime/" + name, "sha256": sha256(RT / name),
                      "kind": "copy", "ownership": ownership})

    support = "Binaries/Win32/PreSequelVR/"
    add("Binaries/Win32/d3d9.dll", "d3d9.dll", "mod-authored")
    add(support + "openxr_loader.dll", "openxr_loader.dll", "licensed")
    add(support + "xr/.tps-xr-owned.txt", "xr-owner.txt", "mod-authored")
    add(support + "README-PreSequelVR.txt", "README-PreSequelVR.txt", "mod-authored")
    add(support + "LICENSE-PreSequelVR.txt", "LICENSE-PreSequelVR.txt", "mod-authored")
    for name in ("LICENSE-OpenXR.txt", "LICENSE-MinHook.txt", "LICENSE-NIS.txt", "LICENSE-TXFG.txt",
                 "THIRD-PARTY-PSVR2.txt"):
        add(support + name, name, "licensed")

    values = json.loads((HERE / "inivalues.json").read_text(encoding="utf-8"))
    files.append({"path": "Binaries/Win32/PreSequelVR.ini", "entry": "", "sha256": "", "kind": "ini",
                  "ownership": "mod-authored", "iniValues": values})

    module = {
        "id": "vr-core",
        "labels": {
            "en": "Native stereo VR, motion-controller aiming, VR HUD, vehicles",
            "pl": "Natywne VR stereo, celowanie kontrolerem, HUD VR, pojazdy",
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
        "rightsEvidence": "Original Trilex runtime (MIT); OpenXR loader, MinHook, NIS, FSR 1 and PSVR2 notices included; no game binaries or assets.",
        "files": files,
        "reason": "",
    }
    game = {
        "id": "presequel",
        "name": "Borderlands: The Pre-Sequel VR",
        "state": "preview",
        "adapter": "PreSequelGameAdapter",
        "steamAppId": "261640",
        "executable": "Binaries/Win32/BorderlandsPreSequel.exe",
        "exeSha256": [EXE_SHA256],
        "modules": [],
    }
    (OUT / "module.json").write_text(json.dumps(module, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    (OUT / "game.json").write_text(json.dumps(game, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"staged {len(files)} files, {len(values)} profile values")


if __name__ == "__main__":
    main()
