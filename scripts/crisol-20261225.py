"""Add Crisol VR to the installer: its package and the unsigned channel 6 catalog.

pack:    PLAYER is the output of tools/build_player_package.py in the CrisolVR repository.
catalog: channel 6 = the signed channel 5 catalog plus Crisol. Channels 1 to 5 stay unchanged for older installers.
Sign the catalog separately with Installer.Tools. Run from the repository root.
"""
import argparse
import base64
import hashlib
import json
from pathlib import Path
import subprocess
import zipfile

VERSION = "0.9.0-20261225"
TAG = "installer-1.1.18"
ARCHIVE = "crisol-vr-core-20261225.zip"
BIN = "CRToiPrototype/Binaries/Win64/"
GAME = "b8422259fde6aaae65f2075c9d26a60abfb1ac4c0f231217d458bfe28418d378"
LICENSED = ("LICENSE", "openxr_loader")


def digest(data):
    return hashlib.sha256(data).hexdigest().upper()


def save(path, data):
    with path.open("x", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, ensure_ascii=False, indent=2)
        f.write("\n")


def pack(args):
    out = args.output / "crisol"
    out.mkdir(parents=True)
    files = []
    for path in sorted(p for p in args.player.rglob("*") if p.is_file()):
        target = path.relative_to(args.player).as_posix()
        data = path.read_bytes()
        entry = "runtime/" + target
        stage = out / "stage" / entry
        stage.parent.mkdir(parents=True, exist_ok=True)
        stage.write_bytes(data)
        files.append(dict(path=target, entry=entry, sha256=digest(data), kind="copy",
                          ownership="licensed" if path.name.startswith(LICENSED) else "mod-authored"))
    module = dict(
        id="vr-core",
        labels=dict(en="OpenXR stereo, tracked hands, motion controls and VR Settings",
                    pl="Stereo OpenXR, śledzenie dłoni, kontrolery ruchowe i ustawienia VR"),
        version=VERSION, state="stable", required=True, dependencies=[], downloadBytes=0,
        downloadUrl=f"https://github.com/trilex07/TrilexModInstaller/releases/download/{TAG}/{ARCHIVE}",
        archiveSha256="", expandedBytes=0, rightsVerified=True,
        rightsEvidence="CrisolVR by Trilex, Khronos OpenXR loader (Apache 2.0), OpenVR (BSD-3-Clause) and AMD FSR 1 (MIT) notices. "
                       "No game files, NVIDIA binaries, user data or third-party game assets.",
        files=files)
    save(out / "module.json", module)
    subprocess.run([args.tools, "pack", out / "module.json", out / "stage", args.output / ARCHIVE], check=True, stdout=subprocess.DEVNULL)
    Path(str(args.output / ARCHIVE) + ".module.json").rename(out / "packed.json")
    packed = json.loads((out / "packed.json").read_bytes())
    data = (args.output / ARCHIVE).read_bytes()
    with zipfile.ZipFile(args.output / ARCHIVE) as z:
        if packed["archiveSha256"].upper() != digest(data) or any(digest(z.read(f["entry"])) != f["sha256"] for f in files):
            raise ValueError("Unexpected package")
    print(ARCHIVE, len(data), digest(data), len(files), "files")


def catalog(args):
    subprocess.run([args.tools, "verify", args.channel5, "catalog/trusted-publisher.pem"], check=True)
    data = json.loads(base64.b64decode(json.loads(args.channel5.read_bytes())["payload"], validate=True))
    major, minor, patch = map(int, data["version"].split("."))
    data["version"] = f"{major}.{minor}.{patch + 1}"
    module = json.loads((args.output / "crisol/packed.json").read_bytes())
    data["games"].append(dict(id="crisol", name="Crisol VR", state="preview", adapter="CrisolGameAdapter", steamAppId="1790930",
                              executable=BIN + "CRToiPrototype-Win64-Shipping.exe", exeSha256=[GAME.upper()], modules=[module]))
    save(args.output / "catalog-c6.json", data)
    print(data["version"], [g["id"] for g in data["games"]])


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mode", choices=("pack", "catalog"))
    parser.add_argument("--tools", required=True, type=Path)
    parser.add_argument("--player", type=Path)
    parser.add_argument("--channel5", type=Path)
    parser.add_argument("--output", required=True, type=Path)
    arguments = parser.parse_args()
    (pack if arguments.mode == "pack" else catalog)(arguments)
