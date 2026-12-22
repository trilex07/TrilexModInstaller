"""Build TPS 494 from the signed 1.1.15 catalogs and the reviewed 0.1.6 archive.

Run from the repository root. Sign the five output catalogs separately with
Installer.Tools. Never use an installed game profile as a package template.
"""
import argparse
import base64
import copy
import hashlib
import json
from pathlib import Path
import subprocess
import zipfile


TAG = "installer-1.1.15-tps-20261222"
VERSION = "0.1.7-20261222"
ARCHIVE = "presequel-vr-core-20261222.zip"
PREVIOUS = "866866AC659506E9ED2AF257A6A37DF7919279DCA45BF62819E34620653FEDF0"
PROXY = "3A222A68CD3D2B0667DD9C16060D67C398A2CB6D802E12ACEEF9CCE8A5078A1E"
SWITCHES = ("NativePhaseWallOnly", "NativeRecenterConsumeMelee",
            "NativeVisorVignette", "NativeTrackedIdleRequestWait")


def digest(data):
    return hashlib.sha256(data).hexdigest().upper()


def save(path, data):
    with path.open("x", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, ensure_ascii=False, indent=2)
        f.write("\n")


def update_readme(data):
    text = data.decode("utf-8").replace("\r\n", "\n")
    changes = {
        "(preview, 2026-12-11)": "(preview, 0.1.7, build 494)",
        "- A PC VR headset with SteamVR (the mod uses SteamVR's 32-bit OpenXR runtime)":
            "- A PC VR headset and a compatible 32-bit OpenXR runtime.\n"
            "- Keep SteamVR installed for setup with Trilex Mod Installer 1.1.15.",
        "3. Start SteamVR, then press Play in Steam.":
            "3. Connect the headset before pressing Play in Steam. For Virtual Desktop, wait until\n"
            "   the headset shows your PC desktop. For SteamVR, wait until it sees the headset.\n"
            "   The mod tries your active 32-bit OpenXR runtime first. Restart TPS to change headsets.",
        "  Both stick clicks       recenter":
            "  Both stick clicks       recenter (press together or click left first)",
        "CHANGES 2026-12-11":
            "CHANGES 2026-12-22\n"
            "- VR Settings > Comfort > Movement direction > Head + body lets your character turn\n"
            "  with your headset. The original Head and Body options are still available.\n"
            "- Smooth turning stops driving the turn when you release the stick.\n"
            "- Recenter filters out the melee click. Click the right stick alone for melee.\n"
            "- Oxygen visor effects and damage cracks move to the edges of your view.\n"
            "- Frame timing changes target occasional small hitches.\n\nCHANGES 2026-12-11",
    }
    for old, new in changes.items():
        if text.count(old) != 1:
            raise ValueError(f"Unexpected previous README near {old}")
        text = text.replace(old, new)
    return text.replace("\n", "\r\n").encode("utf-8")


def pack(args, parent):
    if (parent["version"] != "0.1.6-20261211" or parent["archiveSha256"] != PREVIOUS
            or digest(args.previous.read_bytes()) != PREVIOUS):
        raise ValueError("Unexpected TPS parent")
    dll = args.dll.read_bytes()
    if digest(dll) != PROXY:
        raise ValueError("Expected the reviewed Win32 build 494")
    for marker in (*SWITCHES, "NativeMonoXrPinRuntime", "Head + body"):
        if marker.encode("utf-16-le") not in dll:
            raise ValueError(f"Missing build marker {marker}")

    module = copy.deepcopy(parent)
    profile, = [f for f in module["files"] if f["kind"] == "ini"]
    values = profile["iniValues"]
    for key in ("NativeTrackedClaimRequestWait", "NativeSenseRecenterChord",
                "NativeRenderPhaseTiming", "NativeStatusVignette", "NativeScreenParticleVr",
                "NativeMonoXrLive", "NativeVrSettings"):
        if values.get("Diagnostics/" + key) != "1":
            raise ValueError(f"Missing prerequisite {key}")
    for switch in SWITCHES:
        if "Diagnostics/" + switch in values:
            raise ValueError(f"Unexpected parent setting {switch}")
        values["Diagnostics/" + switch] = "1"

    stage = args.output / "stage"
    entries = [f for f in module["files"] if f["kind"] == "copy"]
    with zipfile.ZipFile(args.previous) as z:
        if sorted(z.namelist()) != sorted(f["entry"] for f in entries):
            raise ValueError("Unexpected parent archive entries")
        for f in entries:
            entry = f["entry"]
            path = stage / entry
            if not path.resolve().is_relative_to(stage.resolve()):
                raise ValueError(entry)
            data = z.read(entry)
            if digest(data) != f["sha256"]:
                raise ValueError(f"Unexpected bytes in {entry}")
            if entry == "runtime/d3d9.dll":
                data = dll
            elif entry == "runtime/README-PreSequelVR.txt":
                data = update_readme(data)
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(data)
            f["sha256"] = digest(data)
    module.update(version=VERSION, archiveSha256="", expandedBytes=0, downloadBytes=0,
                  downloadUrl=f"https://github.com/trilex07/TrilexModInstaller/releases/download/{TAG}/{ARCHIVE}")
    manifest = args.output / "module.json"
    save(manifest, module)
    archive = args.output / "packages" / ARCHIVE
    subprocess.run([args.tools, "pack", manifest, stage, archive], check=True)
    packed = json.loads(Path(str(archive) + ".module.json").read_bytes())
    # The current serializer also emits empty optional fields omitted in 0.1.6.
    # Keep the original module shape in all five catalogs.
    for actual, expected in [(packed, module), *zip(packed["files"], module["files"], strict=True)]:
        for key in actual.keys() - expected.keys():
            if actual[key] is None or (key == "useCurrentSystemVersion" and actual[key] is False):
                del actual[key]
    with zipfile.ZipFile(archive) as z:
        module.update(archiveSha256=digest(archive.read_bytes()), downloadBytes=archive.stat().st_size,
                      expandedBytes=sum(i.file_size for i in z.infolist()))
        if packed != module or digest(z.read("runtime/d3d9.dll")) != PROXY:
            raise ValueError("Unexpected output manifest or proxy")
    return packed


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("tools", "catalogs", "previous", "dll", "output"):
        parser.add_argument("--" + name, required=True, type=Path)
    args = parser.parse_args()
    unsigned = args.output / "unsigned"
    unsigned.mkdir(parents=True)
    for i in range(5):
        name = "catalog" if i == 0 else f"catalog-c{i + 1}"
        path = args.catalogs / (name + ".signed.json")
        subprocess.run([args.tools, "verify", path, "catalog/trusted-publisher.pem"], check=True)
        catalog = json.loads(base64.b64decode(json.loads(path.read_bytes())["payload"], validate=True))
        if catalog["version"] != f"1.1.{165 + i}":
            raise ValueError(f"Unexpected catalog version in {name}")
        game, = [g for g in catalog["games"] if g["id"] == "presequel"]
        current, = game["modules"]
        if i == 0:
            parent = current
            packed = pack(args, parent)
        if current != parent:
            raise ValueError(f"Different TPS module in {name}")
        game["modules"] = [packed]
        catalog["version"] = f"1.1.{170 + i}"
        save(unsigned / (name + ".json"), catalog)
        print(name, catalog["version"], packed["version"])


if __name__ == "__main__":
    main()
