"""Package a Killing Floor 3 VR update and put it into the signed catalog of the live release. One script for every update.

pack:    MOD is the KF3VR repository with --build (the accepted build, compiled with the vest include, and its BUILD.json).
         The launcher, the readme and the notices come from src/KF3VR here. The headset probe comes from --probe.
catalog: the next version of the parent catalog (channel 10) in which only the module of Killing Floor 3 differs.
Sign the catalog separately with Installer.Tools. Run from the repository root.
"""
import argparse
import base64
import hashlib
import json
from pathlib import Path
import subprocess
import zipfile

GAME = "223a7b63b3f25333a8e6e010ec94d14ae85d4b710c29f557e8afcf579b9ad62a"
HERE = ("Launch-KF3VR.ps1", "Play-KF3VR.cmd", "README-KF3VR.txt", "LICENSE-OpenXR.txt", "LICENSE-AMD-FidelityFX.txt")
CONFIG = ("kf3vr_settings.ini", "kf3vr_buttons.ini")
LICENSED = ("LICENSE", "openxr_loader", "TrilexVest/")


def digest(data):
    return hashlib.sha256(data).hexdigest().upper()


def number(version):
    return [int(x) for x in version.split("-")[0].split(".")]


def save(path, data):
    with path.open("x", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, ensure_ascii=False, indent=2)
        f.write("\n")


def player_files(mod, sdk, probe, folder):
    """name -> bytes, with the mod exactly as its BUILD.json describes it."""
    build = json.loads((mod / folder / "BUILD.json").read_bytes())
    stable = {name: (mod / folder / name).read_bytes() for name in ("version.dll", "openxr_loader.dll")}
    if any(digest(data).lower() != build["sha256"][name].lower() for name, data in stable.items()):
        raise ValueError(f"{folder} does not match its BUILD.json")
    files = {name: Path("src/KF3VR", name).read_bytes() for name in HERE}
    # Under a name that nothing loads by itself. The launcher gives it back its own in the folder the game runs from.
    files["kf3vr.dll"] = stable["version.dll"]
    files["openxr_loader.dll"] = stable["openxr_loader.dll"]
    files["kf3vr_headset_probe.exe"] = probe.read_bytes()
    if not all(token in stable["version.dll"] for token in (b"registryAndInit", b"playDot", b"bhaptics")):
        raise ValueError("Missing native vest runtime")
    files["TrilexVest/bhaptics_library.dll"] = (sdk / "lib/x64/bhaptics_library.dll").read_bytes()
    notice=b"bHaptics SDK 2.7.1 - Copyright bHaptics Inc. All rights reserved.\r\nhttps://github.com/bhaptics/tact-cpp2/releases/tag/v2.7.1\r\nhttps://www.bhaptics.com/docs/legals/developer-license/en.pdf\r\n\r\n"
    files["TrilexVest/THIRD_PARTY_NOTICES.txt"] = notice + (sdk / "THIRD_PARTY_NOTICES.txt").read_bytes()
    for name in CONFIG:
        files[name] = subprocess.run(["git", "-C", mod, "show", f"{build['commit']}:config/{name}"], check=True, capture_output=True).stdout
    for name in files:
        if not name.startswith("TrilexVest/") and name.endswith((".txt", ".cmd", ".ini", ".ps1")):
            files[name] = files[name].replace(b"\r\n", b"\n").replace(b"\n", b"\r\n")
    if GAME.upper() not in files["Launch-KF3VR.ps1"].decode("ascii"):
        raise ValueError("The launcher checks for another game build")
    print("mod", build["commit"], build["made"])
    return files


def pack(args):
    out = args.output / "killingfloor3"
    out.mkdir(parents=True)
    files = []
    for name, data in sorted(player_files(args.mod, args.sdk, args.probe, args.build).items()):
        target = "KF3VR/" + name
        entry = "runtime/" + target
        stage = out / "stage" / entry
        stage.parent.mkdir(parents=True, exist_ok=True)
        stage.write_bytes(data)
        files.append(dict(path=target, entry=entry, sha256=digest(data), kind="copy",
                          ownership="licensed" if name.startswith(LICENSED) else "mod-authored"))
    module = dict(
        id="vr-core",
        labels=dict(en="Offline solo in VR: OpenXR stereo, tracked hands, manual reload and VR settings",
                    pl="Offline solo w VR: stereo OpenXR, \u015bledzenie d\u0142oni, r\u0119czne prze\u0142adowanie i ustawienia VR"),
        version=args.version, state="stable", required=True, dependencies=[], downloadBytes=0,
        downloadUrl=f"https://github.com/trilex07/TrilexModInstaller/releases/download/{args.tag}/{args.archive}",
        archiveSha256="", expandedBytes=0, rightsVerified=True,
        rightsEvidence="KF3VR by Trilex, bHaptics SDK 2.7.1 and its notices, Khronos OpenXR loader (Apache 2.0) and AMD FSR 1 (MIT) notices. "
                       "No game files, NVIDIA binaries, user data or third-party game assets.",
        files=files)
    save(out / "module.json", module)
    subprocess.run([args.tools, "pack", out / "module.json", out / "stage", args.output / args.archive], check=True, stdout=subprocess.DEVNULL)
    Path(str(args.output / args.archive) + ".module.json").rename(out / "packed.json")
    packed = json.loads((out / "packed.json").read_bytes())
    data = (args.output / args.archive).read_bytes()
    with zipfile.ZipFile(args.output / args.archive) as z:
        if packed["archiveSha256"].upper() != digest(data) or any(digest(z.read(f["entry"])) != f["sha256"] for f in files):
            raise ValueError("Unexpected package")
    print(args.archive, len(data), digest(data), len(files), "files")


def catalog(args):
    subprocess.run([args.tools, "verify", args.parent, "catalog/trusted-publisher.pem"], check=True)
    data = json.loads(base64.b64decode(json.loads(args.parent.read_bytes())["payload"], validate=True))
    major, minor, patch = map(int, data["version"].split("."))
    data["version"] = f"{major}.{minor}.{patch + 1}"
    module = json.loads((args.output / "killingfloor3/packed.json").read_bytes())
    game, = (g for g in data["games"] if g["id"] == "killingfloor3")
    old = game["modules"][0]["version"]
    if game["exeSha256"] != [GAME.upper()] or not number(old) < number(module["version"]):
        raise ValueError(f"Unexpected KF3 parent {old}")
    game["modules"] = [module]
    save(args.output / "catalog-c10.json", data)
    print(old, "to", module["version"], "in catalog", data["version"], [g["id"] for g in data["games"]])


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mode", choices=("pack", "catalog"))
    parser.add_argument("--tools", required=True, type=Path)
    parser.add_argument("--sdk", type=Path)
    parser.add_argument("--mod", type=Path)
    parser.add_argument("--build", default="build/stable")
    parser.add_argument("--probe", type=Path)
    parser.add_argument("--parent", type=Path)
    parser.add_argument("--version")
    parser.add_argument("--tag")
    parser.add_argument("--archive")
    parser.add_argument("--output", required=True, type=Path)
    arguments = parser.parse_args()
    (pack if arguments.mode == "pack" else catalog)(arguments)
