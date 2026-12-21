"""Reproduce the Steam package and catalogs after Installer.Tools signature checks."""
import base64
import copy
import hashlib
import json
import sys
import zipfile
from pathlib import Path

OUT = Path(__file__).resolve().parents[3] / "artifacts/wonderlands-20261221"
BASE = "68B08DB64EE0748B225F17155D14A3A0E0CE443FA6A140B3F8D07E97BF568F5C"
EPIC = "8E0061051EF41B240A996CDA24EB4FEA6969A84127F53FD1E2340028C2481934"
DLL = "616AE6711E157847A21BA90D41BD18050573E571D232138542482DB52CF684C5"
OLD = "24DD7B0D5DC414C6AC76ECABF24D56DCF4C3F32AE8B7F0C0B9EEC4FCCA41245A"
ASSET = "wonderlands-vr-steam-20261221.zip"
TAG = "installer-1.1.15-wonderlands-20261221"
URL = f"https://github.com/trilex07/TrilexModInstaller/releases/download/{TAG}/{ASSET}"
ARCHIVE = OUT / "release" / ASSET


def digest(data):
    return hashlib.sha256(data).hexdigest().upper()


def check(condition, message):
    if not condition:
        raise ValueError(message)


def write(name, data):
    with (OUT / name).open("x", encoding="utf-8") as f:
        json.dump(data, f, indent=2, ensure_ascii=False)
        f.write("\n")


def catalog(folder, name):
    envelope = json.loads((OUT / folder / f"{name}.signed.json").read_bytes())
    return json.loads(base64.b64decode(envelope["payload"], validate=True))


def profiles(data):
    game, = (g for g in data["games"] if g["id"] == "wonderlands")
    steam, = (p for p in game["buildProfiles"] if p["id"] == "steam")
    epic, = (p for p in game["buildProfiles"] if p["id"] == "epic")
    check(epic["modules"][0]["archiveSha256"] == EPIC, "Epic baseline changed")
    check(game["modules"] == steam["modules"], "Default and Steam must match")
    return game, steam


def next_module(old):
    check(old["archiveSha256"] == BASE and old["version"] == "1.1.7-20261213", "Base changed")
    mod = copy.deepcopy(old)
    mod.update(version="1.1.8-20261221", downloadUrl=URL)
    dll, = (f for f in mod["files"] if f["entry"] == "runtime/xinput1_3.dll")
    check(dll["sha256"] == OLD and dll["kind"] == "copy", "Unexpected prior DLL")
    dll["sha256"] = DLL
    ini, = (f["iniValues"] for f in mod["files"] if f["kind"] == "ini")
    check("Input/HeadSteering" not in ini and "HUD/FollowHead" not in ini, "Review defaults")
    ini.update({"Input/HeadSteering": "0", "HUD/FollowHead": "0"})
    return mod


def stage(tested):
    game, _ = profiles(catalog("base", "catalog-c5"))
    old, = game["modules"]
    previous = OUT / "base/wonderlands-vr-steam-20261213.zip"
    dll = tested.read_bytes()
    check(digest(previous.read_bytes()) == BASE and digest(dll) == DLL, "Build mismatch")
    mod = next_module(old)
    root = OUT / "stage"
    root.mkdir(exist_ok=True)
    with zipfile.ZipFile(previous) as archive:
        for item in old["files"]:
            if item["kind"] == "ini":
                continue
            path = (root / item["entry"]).resolve()
            check(path.is_relative_to(root.resolve()) and item["kind"] == "copy", "Unknown target")
            data = archive.read(item["entry"])
            check(digest(data) == item["sha256"].upper(), item["entry"])
            path.parent.mkdir(parents=True, exist_ok=True)
            content = dll if item["entry"] == "runtime/xinput1_3.dll" else data
            if path.exists():
                check(digest(path.read_bytes()) == digest(content), "Staging file changed")
            else:
                path.write_bytes(content)
    write("previous.json", old)
    write("module.json", mod)


def catalogs(verify):
    mod = json.loads(Path(str(ARCHIVE) + ".module.json").read_bytes())
    check(digest(ARCHIVE.read_bytes()) == mod["archiveSha256"], "Bad archive digest")
    check(ARCHIVE.stat().st_size == mod["downloadBytes"], "Bad archive length")
    with zipfile.ZipFile(ARCHIVE) as archive:
        files = {f["entry"]: f["sha256"] for f in mod["files"] if f["kind"] == "copy"}
        check(sorted(archive.namelist()) == sorted(files), "Unexpected archive entries")
        for entry, sha in files.items():
            check(digest(archive.read(entry)) == sha.upper(), entry)
        check(sum(f.file_size for f in archive.infolist()) == mod["expandedBytes"], "Expanded bytes")
    for channel in range(1, 6):
        name = "catalog" if channel == 1 else f"catalog-c{channel}"
        data = catalog("base", name)
        check(data["version"] == f"1.1.{148+channel}", "Catalog advanced")
        game, steam = profiles(data)
        old, = game["modules"]
        expected = next_module(old)
        for key in ("archiveSha256", "downloadBytes", "expandedBytes"):
            expected[key] = mod[key]
        check(mod == expected, "Unexpected package metadata change")
        data["version"] = f"1.1.{153+channel}"
        game["modules"] = steam["modules"] = [mod]
        if verify:
            check(data == catalog("release", name), f"Unexpected changes in {name}")
        else:
            write(name + ".unsigned.json", data)
        print(name, data["version"], mod["version"])


if __name__ == "__main__":
    if len(sys.argv) == 3 and sys.argv[1] == "stage":
        stage(Path(sys.argv[2]))
    elif sys.argv[1:] in (["catalogs"], ["verify"]):
        catalogs(sys.argv[1] == "verify")
    else:
        raise SystemExit("stage <tested DLL> | catalogs | verify")
