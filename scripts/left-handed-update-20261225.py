"""Build the left-handed update of eight mods from the signed catalogs 1.1.180-184 and the published packages.

pack:     new DLL and README in each published package, every managed profile unchanged.
catalogs: five unsigned catalogs with the new modules. Sign them separately with Installer.Tools.
Run from the repository root. Never use an installed game profile as a package template.
"""
import argparse
import base64
import copy
import hashlib
import json
from pathlib import Path
import subprocess
import zipfile

TAG = "installer-1.1.17-left-handed-20261225"
BASE = "https://github.com/trilex07/TrilexModInstaller/releases/download/"
LEFT = "Left-handed mode and Swap sticks are new in VR Settings, both off by default."
RETRY = "The mod keeps trying to start VR for three minutes when the headset software is still starting."


def bl3():
    note = ("VR Settings has Left-handed mode and Swap sticks, both off by default.\n"
            "The mod keeps trying to start VR for three minutes when the headset software\nis still starting.\n\n")
    return {"The installer's PSVR2 Toolkit setup": note + "The installer's PSVR2 Toolkit setup"}


# parent archive -> game, module version, new archive, DLL entry, DLL key, README edits
PACKAGES = {
    "singularity-vr-core-20261204-centurion.zip": (
        "singularity", "v15-20261225-left-handed", "singularity-vr-core-20261225.zip", "Binaries/d3d9.dll", "singularity", None),
    "darkness2-vr-core-20261203-controls.zip": (
        "darkness2", "1.1.6-20261225", "darkness2-vr-core-20261225.zip", "d3d9.dll", "darkness2", None),
    "wonderlands-vr-steam-20261221.zip": (
        "wonderlands", "1.1.9-20261225", "wonderlands-vr-steam-20261225.zip", "runtime/xinput1_3.dll", "wonderlands", None),
    "wonderlands-vr-epic-20261221.zip": (
        "wonderlands", "1.1.9-20261225", "wonderlands-vr-epic-20261225.zip", "runtime/xinput1_3.dll", "wonderlands-epic", None),
    "rapture-vr-core-20261212.zip": (
        "rapture", "0.1.0-20261225", "rapture-vr-core-20261225.zip", "runtime/dinput8.dll", "rapture", None),
    "borderlands3-vr-steam-20261222.zip": (
        "borderlands3", "2026.12.25-dlss-steam", "borderlands3-vr-steam-20261225.zip", "runtime/xinput1_3.dll", "bl3", bl3()),
    "borderlands3-vr-steam-20261222-nodlss.zip": (
        "borderlands3", "2026.12.25-steam", "borderlands3-vr-steam-20261225-nodlss.zip", "runtime/xinput1_3.dll", "bl3", bl3()),
    "borderlands3-vr-epic-20261222.zip": (
        "borderlands3", "2026.12.25-dlss-epic-preview", "borderlands3-vr-epic-20261225.zip", "runtime/xinput1_3.dll", "bl3-epic", bl3()),
    "borderlands3-vr-epic-20261222-nodlss.zip": (
        "borderlands3", "2026.12.25-epic-preview", "borderlands3-vr-epic-20261225-nodlss.zip", "runtime/xinput1_3.dll", "bl3-epic", bl3()),
    "presequel-vr-core-20261222.zip": (
        "presequel", "0.1.8-20261225", "presequel-vr-core-20261225.zip", "runtime/d3d9.dll", "presequel", {
            "(preview, 0.1.7, build 494)": "(preview, 0.1.8, build 496)",
            "- Do not run the game as administrator. A third-party OpenXR API layer registered\n"
            "  for 32-bit programs keeps VR off.": "- Do not run the game as administrator.",
            "CHANGES 2026-12-22\n": f"CHANGES 2026-12-25\n- VR starts on PCs where another program left OpenXR layer settings behind.\n- {RETRY}\n"
                                    f"- {LEFT}\n\nCHANGES 2026-12-22\n"}),
    "trepang2-vr-core-20261225.zip": (
        "trepang2", "0.2.1-20261225", "trepang2-vr-core-20261225b.zip", "runtime/xinput1_3.dll", "trepang2", {
            "CHANGES 2026-12-25\n": f"CHANGES 2026-12-25\n- {LEFT}\n- {RETRY}\n"}),
    "martha-vr-core-20261221b.zip": (
        "martha", "0.1.2-20261225", "martha-vr-core-20261225.zip", "runtime/xinput1_3.dll", "martha", {
            "Preview 0.1.1-20261221": "Preview 0.1.2-20261225",
            "Hold both stick buttons for 0.75 seconds": "Left-handed mode and Swap sticks are in VR Settings, both off by default.\n\n"
                                                       "Hold both stick buttons for 0.75 seconds"}),
}


def digest(data):
    return hashlib.sha256(data).hexdigest().upper()


def save(path, data):
    with path.open("x", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, ensure_ascii=False, indent=2)
        f.write("\n")


def readme(data, changes):
    raw = data.decode("utf-8")
    text = raw.replace("\r\n", "\n")
    for old, new in changes.items():
        if text.count(old) != 1:
            raise ValueError(f"Unexpected previous README near {old}")
        text = text.replace(old, new)
    return (text.replace("\n", "\r\n") if "\r\n" in raw else text).encode("utf-8")


def modules(catalog):
    for game in catalog["games"]:
        for holder in [game, *(game.get("buildProfiles") or [])]:
            for index, module in enumerate(holder["modules"]):
                yield game["id"], holder["modules"], index, module


def catalogs(args):
    for i in range(5):
        name = "catalog" if i == 0 else f"catalog-c{i + 1}"
        path = args.catalogs / (name + ".signed.json")
        subprocess.run([args.tools, "verify", path, "catalog/trusted-publisher.pem"], check=True)
        catalog = json.loads(base64.b64decode(json.loads(path.read_bytes())["payload"], validate=True))
        if catalog["version"] != f"1.1.{180 + i}":
            raise ValueError(f"Unexpected catalog version in {name}")
        yield i, name, catalog


def parents(args):
    found = {}
    for _, _, catalog in catalogs(args):
        for game, _, _, module in modules(catalog):
            name = module["downloadUrl"].rsplit("/", 1)[-1]
            if name in PACKAGES and found.setdefault(name, module) != module:
                raise ValueError(f"Different modules for {name}")
    if set(found) != set(PACKAGES):
        raise ValueError(f"Missing in the catalogs: {set(PACKAGES) - set(found)}")
    return found


def pack(args, name, parent):
    game, version, archive_name, dll_entry, key, changes = PACKAGES[name]
    previous = args.previous / name
    if digest(previous.read_bytes()) != parent["archiveSha256"].upper():
        raise ValueError(f"Unexpected parent {name}")
    dlls = json.loads(args.dlls.read_text())  # key -> [path, sha256 of the tested build]
    dll = Path(dlls[key][0]).read_bytes()
    if digest(dll) != dlls[key][1].upper():
        raise ValueError(f"Expected the tested DLL for {key}")
    module = copy.deepcopy(parent)
    out = args.output / Path(archive_name).stem
    out.mkdir(parents=True)
    changed = set()
    with zipfile.ZipFile(previous) as z:
        entries = [f for f in module["files"] if f["kind"] == "copy"]
        if sorted(z.namelist()) != sorted(f["entry"] for f in entries):
            raise ValueError(f"Unexpected entries in {name}")
        for f in entries:
            data = old = z.read(f["entry"])
            if digest(data) != f["sha256"].upper():
                raise ValueError(f"Unexpected bytes in {f['entry']}")
            if f["entry"] == dll_entry:
                data = dll
            elif changes and "/README" in "/" + f["entry"]:
                data = readme(data, changes)
            if data != old:
                changed.add(f["entry"])
                f["sha256"] = digest(data) if f["sha256"].isupper() else digest(data).lower()
            path = out / "stage" / f["entry"]
            if not path.resolve().is_relative_to((out / "stage").resolve()):
                raise ValueError(f["entry"])
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(data)
    if len(changed) != (2 if changes else 1) or dll_entry not in changed:
        raise ValueError(f"Unexpected change set {changed}")
    module.update(version=version, archiveSha256="", expandedBytes=0, downloadBytes=0,
                  downloadUrl=f"{BASE}{TAG}/{archive_name}")
    save(out / "module.json", module)
    archive = args.output / "packages" / archive_name
    archive.parent.mkdir(exist_ok=True)
    subprocess.run([args.tools, "pack", out / "module.json", out / "stage", archive], check=True, stdout=subprocess.DEVNULL)
    packed = json.loads(Path(str(archive) + ".module.json").read_bytes())
    # Keep the parent's module shape: the serializer also emits empty optional fields.
    for actual, expected in [(packed, module), *zip(packed["files"], module["files"], strict=True)]:
        for k in actual.keys() - expected.keys():
            if actual[k] is None or (k == "useCurrentSystemVersion" and actual[k] is False):
                del actual[k]
    with zipfile.ZipFile(archive) as z:
        module.update(archiveSha256=digest(archive.read_bytes()), downloadBytes=archive.stat().st_size,
                      expandedBytes=sum(i.file_size for i in z.infolist()))
        if packed != module or z.read(dll_entry) != dll:
            raise ValueError(f"Unexpected output manifest or DLL for {archive_name}")
    save(args.output / (archive_name + ".release.json"), packed)
    print(game, version, archive_name, sorted(changed), packed["archiveSha256"][:8])


def write_catalogs(args):
    new = {name: json.loads((args.output / (p[2] + ".release.json")).read_text(encoding="utf-8"))
           for name, p in PACKAGES.items() if p[0] not in (args.skip or ())}
    unsigned = args.output / "unsigned"
    unsigned.mkdir()
    for i, name, catalog in catalogs(args):
        count = 0
        for _, holder, index, module in modules(catalog):
            parent = module["downloadUrl"].rsplit("/", 1)[-1]
            if parent in new:
                holder[index] = new[parent]
                count += 1
        catalog["version"] = f"1.1.{185 + i}"
        save(unsigned / (name + ".json"), catalog)
        print(name, catalog["version"], count, "modules")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mode", choices=("pack", "catalogs"))
    for name in ("tools", "catalogs", "previous", "dlls", "output"):
        parser.add_argument("--" + name, required=True, type=Path)
    parser.add_argument("--only", nargs="*", help="DLL keys to pack; default all")
    parser.add_argument("--skip", nargs="*", help="Games that keep their published module in the catalogs")
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    if args.mode == "catalogs":
        write_catalogs(args)
        return
    for name, parent in parents(args).items():
        if not args.only or PACKAGES[name][4] in args.only:
            pack(args, name, parent)


if __name__ == "__main__":
    main()
