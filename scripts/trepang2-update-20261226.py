"""Build Trepang2 VR 0.2.2-20261226 from the signed 1.1.18 catalogs and the published 20261225b package.

Run from the repository root. Sign the six output catalogs separately with Installer.Tools.
Never use an installed game profile as a package template.
"""
import argparse
import base64
import copy
import hashlib
import json
from pathlib import Path
import subprocess
import zipfile

TAG = "installer-1.1.18-trepang2-20261226"
VERSION = "0.2.2-20261226"
ARCHIVE = "trepang2-vr-core-20261226.zip"
PREVIOUS = "5C112191C9651C80AAB3C86809ABC22D37A480646BB69C3469846D5D597BB2C1"
# On for everyone. The three comfort options stay out of the profile: they are off in the mod and belong to the player.
NEW_SETTINGS = {"Hands/BarrelAlign": "1", "Input/EasyDropKick": "1"}
PLAYER_SETTINGS = ("Input/AutoSprint", "Comfort/CrouchLowersView", "Comfort/RoomScale", "Hands/AimPitchOffsetDeg", "Input/SwapSticks")


def digest(data):
    return hashlib.sha256(data).hexdigest().upper()


def save(path, data):
    with path.open("x", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, ensure_ascii=False, indent=2)
        f.write("\n")


def update_readme(data):
    text = data.decode("utf-8").replace("\r\n", "\n")
    changes = {
        "(preview, 2026-12-25)": "(preview, 2026-12-26)",
        "L3 + R3 (or F9)         recenter while stationary, dropkick during a sprint jump":
            "L3 + R3 (or F9)         recenter while stationary\n"
            "  Melee (right stick click) during a running jump: drop kick",
        "CHANGES 2026-12-25\n":
            "CHANGES 2026-12-26\n"
            "- Shots leave from the barrel of the gun you see. They started about 20 cm beside it.\n"
            "- Dual wield: each trigger fires the gun in its own hand from the first shot.\n"
            "- Drop kick: melee during a running jump is enough.\n"
            "- Cutscenes: camera shake is off from the first frame, anti-aliasing works with DLSS on.\n"
            "- New in VR Settings > Controls, off by default: Sprint on Full Stick, Crouch Lowers View, Room Scale.\n\n"
            "CHANGES 2026-12-25\n",
    }
    for old, new in changes.items():
        if text.count(old) != 1:
            raise ValueError(f"Unexpected previous README near {old}")
        text = text.replace(old, new)
    return text.replace("\n", "\r\n").encode("utf-8")


def pack(args, parent):
    if (parent["version"] != "0.2.1-20261225" or parent["archiveSha256"] != PREVIOUS
            or digest(args.previous.read_bytes()) != PREVIOUS):
        raise ValueError("Unexpected Trepang2 parent")
    dll = args.dll.read_bytes()
    if digest(dll) != args.dll_sha256.upper():
        raise ValueError("Expected the tested DLL")
    if b"barrel of weapon mesh" not in dll or b"T2VR_LAB" in dll:
        raise ValueError("DLL without the barrel fix, or a lab build")
    module = copy.deepcopy(parent)
    stage = args.output / "stage"
    entries = [f for f in module["files"] if f["kind"] == "copy"]
    with zipfile.ZipFile(args.previous) as z:
        if sorted(z.namelist()) != sorted(f["entry"] for f in entries):
            raise ValueError("Unexpected parent archive entries")
        for f in entries:
            data = z.read(f["entry"])
            if digest(data) != f["sha256"].upper():
                raise ValueError(f"Unexpected bytes in {f['entry']}")
            if f["entry"] == "runtime/xinput1_3.dll":
                data = dll
            elif f["entry"] == "runtime/README-Trepang2VR.txt":
                data = update_readme(data)
            path = stage / f["entry"]
            if not path.resolve().is_relative_to(stage.resolve()):
                raise ValueError(f["entry"])
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(data)
            f["sha256"] = digest(data)
    profile, = [f for f in module["files"] if f["kind"] == "ini"]
    values = profile["iniValues"]
    if any(k in values for k in (*NEW_SETTINGS, *PLAYER_SETTINGS)):
        raise ValueError("Unexpected settings in the parent profile")
    values.update(NEW_SETTINGS)
    module.update(version=VERSION, archiveSha256="", expandedBytes=0, downloadBytes=0,
                  downloadUrl=f"https://github.com/trilex07/TrilexModInstaller/releases/download/{TAG}/{ARCHIVE}")
    manifest = args.output / "module.json"
    save(manifest, module)
    archive = args.output / "packages" / ARCHIVE
    subprocess.run([args.tools, "pack", manifest, stage, archive], check=True)
    packed = json.loads(Path(str(archive) + ".module.json").read_bytes())
    # Keep the parent's module shape: the serializer also emits empty optional fields.
    for actual, expected in [(packed, module), *zip(packed["files"], module["files"], strict=True)]:
        for key in actual.keys() - expected.keys():
            if actual[key] is None or (key == "useCurrentSystemVersion" and actual[key] is False):
                del actual[key]
    with zipfile.ZipFile(archive) as z:
        module.update(archiveSha256=digest(archive.read_bytes()), downloadBytes=archive.stat().st_size,
                      expandedBytes=sum(i.file_size for i in z.infolist()))
        if packed != module or z.read("runtime/xinput1_3.dll") != dll:
            raise ValueError("Unexpected output manifest or DLL")
    return packed


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("tools", "catalogs", "previous", "dll", "output"):
        parser.add_argument("--" + name, required=True, type=Path)
    parser.add_argument("--dll-sha256", required=True)
    args = parser.parse_args()
    unsigned = args.output / "unsigned"
    unsigned.mkdir(parents=True)
    packed = None
    for i in range(6):
        name = "catalog" if i == 0 else f"catalog-c{i + 1}"
        path = args.catalogs / (name + ".signed.json")
        subprocess.run([args.tools, "verify", path, "catalog/trusted-publisher.pem"], check=True)
        catalog = json.loads(base64.b64decode(json.loads(path.read_bytes())["payload"], validate=True))
        if catalog["version"] != f"1.1.{185 + i}":
            raise ValueError(f"Unexpected catalog version in {name}")
        games = [g for g in catalog["games"] if g["id"] == "trepang2"]
        # Channels 1 and 2 serve installers without Trepang2 support.
        if len(games) != (1 if i >= 2 else 0):
            raise ValueError(f"Unexpected Trepang2 entry in {name}")
        if games:
            current, = games[0]["modules"]
            if packed is None:
                parent = current
                packed = pack(args, parent)
            if current != parent:
                raise ValueError(f"Different Trepang2 module in {name}")
            games[0]["modules"] = [packed]
        catalog["version"] = f"1.1.{191 + i}"
        save(unsigned / (name + ".json"), catalog)
        print(name, catalog["version"], packed["version"] if games else "no Trepang2")


if __name__ == "__main__":
    main()
