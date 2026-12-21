"""Reproduce the Epic package and catalogs after Installer.Tools signature checks."""
import base64
import copy
import hashlib
import json
import sys
import zipfile
from pathlib import Path

OUT = Path(__file__).resolve().parents[3] / "artifacts/wonderlands-epic-20261221"
BASE = "8E0061051EF41B240A996CDA24EB4FEA6969A84127F53FD1E2340028C2481934"
STEAM = "819AD2F09615709A30C836F5971543B8480F05C8A55A6F8C69D26C285931545A"
DLL = "33E65CA0840E51A1B057E3CEB21383A67CB22266B24BB3307CA12173D09122B3"
OLD = "7B02958EF940EC0FF8C962AD33DD248003042591C89600736D67379F3D78F823"
ASSET = "wonderlands-vr-epic-20261221.zip"
TAG = "installer-1.1.15-wonderlands-epic-20261221"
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


def epic_profile(data):
    game, = (g for g in data["games"] if g["id"] == "wonderlands")
    steam, = (p for p in game["buildProfiles"] if p["id"] == "steam")
    epic, = (p for p in game["buildProfiles"] if p["id"] == "epic")
    check(steam["modules"][0]["archiveSha256"] == STEAM, "Steam baseline changed")
    check(game["modules"] == steam["modules"], "Default and Steam must match")
    return epic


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
    epic = epic_profile(catalog("base", "catalog-c5"))
    old, = epic["modules"]
    previous = OUT / "base/wonderlands-vr-epic-20261213.zip"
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
        check(data["version"] == f"1.1.{153+channel}", "Catalog advanced")
        epic = epic_profile(data)
        old, = epic["modules"]
        expected = next_module(old)
        for key in ("archiveSha256", "downloadBytes", "expandedBytes"):
            expected[key] = mod[key]
        # The previous Epic catalog omits optional fields. Installer.Tools
        # materializes these defaults when writing the package receipt. Keep
        # the compact signed format and check every expanded field as well.
        receipt = copy.deepcopy(expected)
        for key in ("publisherReview", "localizedReasons"):
            receipt.setdefault(key, None)
        for item in receipt["files"]:
            item.setdefault("useCurrentSystemVersion", False)
            for key in ("iniValues", "sourcePath", "beforeSha256", "sourceCodec",
                        "sourceSha256", "sourceBytes", "sourceOffset", "decodedBytes",
                        "decodedSha256", "recipe", "systemSource"):
                item.setdefault(key, None)
        check(mod == receipt, "Unexpected package metadata change")
        data["version"] = f"1.1.{158+channel}"
        epic["modules"] = [expected]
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
