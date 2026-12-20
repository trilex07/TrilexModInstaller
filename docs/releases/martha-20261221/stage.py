"""Build the Martha VR profile from the tested 3eb3735 headset package."""
import base64
import configparser
import hashlib
import json
from pathlib import Path
import sys

HERE = Path(__file__).resolve().parent
OUT = HERE.parents[2] / "artifacts" / HERE.name
ASSET = "martha-vr-core-20261221.zip"
BASE = "https://github.com/trilex07/TrilexModInstaller/releases/download/installer-1.1.15/"
BIN = "MID/Binaries/Win64/"
FILES = {
    "bin/xinput1_3.dll": ("xinput1_3.dll", "1775F06C7B7A4F819BF0F3D145E1B6E76CE697B7659BFC845E6624C695FEB5FB"),
    "bin/mvr_openxr_loader.dll": ("mvr_openxr_loader.dll", "66946EA6E9CC2649E299EC412521C5EAFE56C635D05055097FE4DB81E11932DF"),
    "LICENSE": ("MarthaVR/LICENSE-MarthaVR.txt", "A09099C254A8F2B6A635565D443DD4F9D553E3A030666F7613BFA12E4FC7D4F6"),
    "licenses/MinHook.txt": ("MarthaVR/LICENSE-MinHook.txt", "4F21F857550D7BE854DA6EA5F2DA4E6775CA4E3FBB535E4F3D961C47D0BF3335"),
    "licenses/OpenXR.txt": ("MarthaVR/LICENSE-OpenXR.txt", "3DDF9BE5C28FE27DAD143A5DC76EEA25222AD1DD68934A047064E56ED2FA40C5"),
}


def digest(data):
    return hashlib.sha256(data).hexdigest().upper()


def read(path, expected):
    data = path.read_bytes()
    if digest(data) != expected:
        raise ValueError(f"Unexpected input {path.name}")
    return data


def write(path, data):
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n", encoding="utf-8", newline="\n")


def stage(package):
    raw = read(package / "config/MarthaVR.foveated.ini",
               "451B444DB5195572ECD0FE38E895A89DB68BB3A4502CDD8B4C88E3BA5F70F9CA")
    config = configparser.ConfigParser(interpolation=None)
    config.optionxform = str
    config.read_string(raw.decode("utf-8-sig"))
    values = {f"{s}/{k}": v for s in config.sections() for k, v in config[s].items()}
    # The physical run had the OpenXR resolution option enabled by user preferences.
    # Seed this option without shipping a user file or modifying saved preferences.
    values["Graphics/RuntimeResolution"] = "1"
    files = []
    folder = OUT / "stage" / "runtime"
    folder.mkdir(parents=True, exist_ok=False)

    def add(data, target, owner):
        name = Path(target).name
        (folder / name).write_bytes(data)
        files.append(dict(path=BIN + target, entry="runtime/" + name, sha256=digest(data),
                          kind="copy", ownership=owner))

    for source, (target, pin) in FILES.items():
        owner = "mod-authored" if source in ("bin/xinput1_3.dll", "LICENSE") else "licensed"
        add(read(package / source, pin), target, owner)
    add((HERE / "README-MarthaVR.txt").read_bytes(), "MarthaVR/README-MarthaVR.txt", "mod-authored")
    files.append(dict(path=BIN + "MarthaVR.ini", entry="", sha256="", kind="ini",
                      ownership="mod-authored", iniValues=values))
    write(OUT / "module.json", dict(
        id="vr-core", state="stable", required=True, version="0.1.0-20261221",
        labels={"en": "Native OpenXR stereo, tracked hands, motion controls and VR settings",
                "pl": "Natywne stereo OpenXR, śledzenie dłoni, kontrolery ruchowe i ustawienia VR"},
        dependencies=[], downloadBytes=0, downloadUrl=BASE + ASSET, archiveSha256=None, expandedBytes=0,
        files=files, rightsVerified=True, reason="",
        rightsEvidence="MarthaVR 3eb3735 (MIT), MinHook and Khronos OpenXR loader with notices. No game files, SDK binaries from NVIDIA, user data or third-party game assets."))


def catalog():
    # The caller verifies the base signature with the pinned installer public key.
    base = read(OUT / "base/catalog-c4.signed.json",
                "F9858695C555A3E64213E887A2766A6E94C47D1DC1312A615395B6DBEBC6BF3B")
    current = json.loads(base64.b64decode(json.loads(base)["payload"]))
    if current["version"] != "1.1.152" or any(g["id"] == "martha" for g in current["games"]):
        raise ValueError("Unexpected base catalog")
    module = json.loads((OUT / "release" / (ASSET + ".module.json")).read_bytes())
    read(OUT / "release" / ASSET, module["archiveSha256"])
    current["version"] = "1.1.153"
    current["games"].append(dict(
        id="martha", name="Martha Is Dead VR", state="preview", adapter="MarthaGameAdapter",
        steamAppId="515960", executable=BIN + "MID-Win64-Shipping.exe",
        exeSha256=["15CE01C2D4A29590463810FE3FCAF7D37E9AA9C1FA81586487F48B46E211D705"],
        modules=[module]))
    write(OUT / "catalog-c5.unsigned.json", current)


if __name__ == "__main__":
    if len(sys.argv) == 2 and sys.argv[1] == "catalog":
        catalog()
    elif len(sys.argv) == 3 and sys.argv[1] == "stage":
        stage(Path(sys.argv[2]))
    else:
        sys.exit("Use stage <path to MarthaVR-3eb3735> or catalog")
