"""Build Trepang2 VR 0.2.0-20261224 from the signed 1.1.15 catalogs and the published 20261220 package.

Run from the repository root. Sign the five output catalogs separately with Installer.Tools.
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

TAG = "installer-1.1.15-trepang2-20261224"
VERSION = "0.2.0-20261224"
ARCHIVE = "trepang2-vr-core-20261224.zip"
PREVIOUS = "0CF9EC3874DD95B5F3DABDEE8B2107794FAC1FD82C1323E4490F00DF9EA530C9"


def digest(data):
    return hashlib.sha256(data).hexdigest().upper()


def save(path, data):
    with path.open("x", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, ensure_ascii=False, indent=2)
        f.write("\n")


def update_readme(data):
    text = data.decode("utf-8").replace("\r\n", "\n")
    changes = {
        "(preview, 2026-12-20)": "(preview, 2026-12-24)",
        "FEATURES (PREVIEW)":
            "CHANGES 2026-12-24\n"
            "- VR Settings > Controls > Weapon Pitch tilts the weapon and its aim up or down, 1 degree per step.\n"
            "- VR Settings > Controls > Comfort Vignette can now be turned off on DirectX 12.\n\n"
            "FEATURES (PREVIEW)",
    }
    for old, new in changes.items():
        if text.count(old) != 1:
            raise ValueError(f"Unexpected previous README near {old}")
        text = text.replace(old, new)
    return text.replace("\n", "\r\n").encode("utf-8")


def pack(args, parent):
    if (parent["version"] != "0.2.0-20261220" or parent["archiveSha256"] != PREVIOUS
            or digest(args.previous.read_bytes()) != PREVIOUS):
        raise ValueError("Unexpected Trepang2 parent")
    dll = args.dll.read_bytes()
    if digest(dll) != args.dll_sha256.upper():
        raise ValueError("Expected the tested DLL")
    if b"WEAPON PITCH" not in dll or b"D3D11 PATH ONLY FOR NOW" in dll:
        raise ValueError("DLL without the new options")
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
    # The profile stays as it was. AimPitchOffsetDeg is left out on purpose: a managed value would
    # overwrite an angle a player already set by hand.
    if any("Hands/AimPitchOffsetDeg" in (f.get("iniValues") or {}) for f in module["files"]):
        raise ValueError("Weapon pitch must stay a player setting")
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
    for i in range(5):
        name = "catalog" if i == 0 else f"catalog-c{i + 1}"
        path = args.catalogs / (name + ".signed.json")
        subprocess.run([args.tools, "verify", path, "catalog/trusted-publisher.pem"], check=True)
        catalog = json.loads(base64.b64decode(json.loads(path.read_bytes())["payload"], validate=True))
        if catalog["version"] != f"1.1.{170 + i}":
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
        catalog["version"] = f"1.1.{175 + i}"
        save(unsigned / (name + ".json"), catalog)
        print(name, catalog["version"], packed["version"] if games else "no Trepang2")


if __name__ == "__main__":
    main()
