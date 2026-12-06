"""Stage the 2026-12-06 RaptureVR module for TrilexModInstaller installer-1.1.6 (no nvngx_dlss.dll)."""
import hashlib
import json
import shutil
from pathlib import Path

ROOT = Path(r"C:\Users\Trilex\vr-mods\installer-1.1.6b-20261205")
MOD = Path(r"d:\projekty\rapturevr")
OUT = ROOT / "artifacts" / "rapture-20261206"
STAGE = OUT / "stage"
RT = STAGE / "runtime"
TAG = "20261206"
RELEASE = "installer-1.1.6"

EXPECTED = {
    "dinput8.dll": (MOD / "build/Release/dinput8.dll", "2D6F4DA7DF3EF914C8E282BB92D2A5D80BEFD2DBE3CC0EDB1EF8CFD27590A24D"),
    "openxr_loader.dll": (MOD / "build/Release/openxr_loader.dll", "66946EA6E9CC2649E299EC412521C5EAFE56C635D05055097FE4DB81E11932DF"),
    "RaptureVR.ini": (MOD / "config/RaptureVR.vr-camera.ini", None),
    "LICENSE-OpenXR.txt": (
        Path(r"C:\Users\Trilex\vr-mods\TrilexModInstaller\artifacts\installer-1.1.0-gaze-20261109\bundle\licenses\wonderlands\LICENSE-OpenXR.txt"),
        "3DDF9BE5C28FE27DAD143A5DC76EEA25222AD1DD68934A047064E56ED2FA40C5",
    ),
}

UI_ART = [
    "panel_bg.png", "header.png", "button_normal.png", "button_hover.png",
    "button_selected.png", "button_accent.png", "controllers.png",
    "icon_walk.png", "icon_turn.png", "icon_snap.png", "icon_eye.png",
    "icon_screen.png", "icon_recentre.png", "icon_sharpen.png",
    "icon_vignette.png", "icon_controls.png", "icon_reset.png",
]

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

RaptureVR is a fan VR modification. It contains no game binaries or game assets;
"Everybody's Gone to the Rapture" belongs to its owners. The VR panel art in
RaptureVR-ui is original Trilex art.
"""


def sha256(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest().upper()


def main() -> None:
    if STAGE.exists():
        shutil.rmtree(STAGE)
    (RT / "RaptureVR-ui").mkdir(parents=True, exist_ok=True)

    for name, (src, want_sha) in EXPECTED.items():
        if want_sha is not None:
            got = sha256(src)
            assert got == want_sha, f"{name} hash mismatch: {got} != {want_sha}"
        shutil.copyfile(src, RT / name)

    dll = (RT / "dinput8.dll").read_bytes().upper()
    assert b"VCRUNTIME140" not in dll and b"MSVCP140" not in dll, "dinput8.dll must use static CRT"

    ini = (RT / "RaptureVR.ini").read_text("utf-8", errors="replace")
    for key in ("SafeMode=0", "VrCamera=1", "GameCfgPreset=1", "RenderSizeFromRuntime=1", "VrCameraCanted=0", "XrFrameGenMotion=1"):
        assert key in ini, f"VR profile lacks {key}"

    (RT / "LICENSE-RaptureVR.txt").write_text(MIT, encoding="utf-8", newline="\r\n")
    for name in UI_ART:
        shutil.copyfile(MOD / "assets/ui" / name, RT / "RaptureVR-ui" / name)

    files = []

    def add(target: str, entry: str, ownership: str) -> None:
        files.append({
            "path": target,
            "entry": entry,
            "sha256": sha256(STAGE / entry),
            "kind": "copy",
            "ownership": ownership,
        })

    add("Bin64/dinput8.dll", "runtime/dinput8.dll", "mod-authored")
    add("Bin64/openxr_loader.dll", "runtime/openxr_loader.dll", "licensed")
    add("Bin64/RaptureVR.ini", "runtime/RaptureVR.ini", "mod-authored")
    add("Bin64/LICENSE-RaptureVR.txt", "runtime/LICENSE-RaptureVR.txt", "mod-authored")
    add("Bin64/LICENSE-OpenXR.txt", "runtime/LICENSE-OpenXR.txt", "licensed")
    for name in UI_ART:
        add(f"Bin64/RaptureVR-ui/{name}", f"runtime/RaptureVR-ui/{name}", "mod-authored")

    package = f"rapture-vr-core-{TAG}.zip"
    module = {
        "id": "vr-core",
        "labels": {
            "en": "Native stereo VR, head tracking, controllers, VR panel",
            "pl": "Natywne VR stereo, śledzenie głowy, kontrolery, panel VR",
        },
        "version": f"0.1.0-{TAG}",
        "state": "stable",
        "required": True,
        "dependencies": [],
        "downloadBytes": 0,
        "downloadUrl": f"https://github.com/trilex07/TrilexModInstaller/releases/download/{RELEASE}/{package}",
        "archiveSha256": "",
        "expandedBytes": 0,
        "rightsVerified": True,
        "rightsEvidence": "Original Trilex runtime (MIT) and original Trilex panel art; OpenXR loader Apache-2.0 notice included; no game binaries or assets.",
        "files": files,
        "reason": "",
    }
    (OUT / "module.json").write_text(json.dumps(module, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"staged {package}: {len(files)} files, ini={sha256(RT / 'RaptureVR.ini')[:16]}")


if __name__ == "__main__":
    main()
