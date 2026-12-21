"""Reproduce the Martha VR 0.1.1 package and the channel 5 catalog after Installer.Tools signature checks."""
import base64
import copy
import hashlib
import json
import sys
import zipfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
OUT = HERE.parents[2] / "artifacts/martha-start-20261221"
BASE = "3F433041CCC1BEEBF9CE19A7DA28D5267383946243C4D74E3E7EF9C960A74DD0"
OLD = "1775F06C7B7A4F819BF0F3D145E1B6E76CE697B7659BFC845E6624C695FEB5FB"
DLL = "C482660594FC5C27E3D67066194D0C6C4A983FA4E7D362B754A45A96857539B7"
SOURCE = "MarthaVR 800f46e (MIT)"
ASSET = "martha-vr-core-20261221b.zip"
TAG = "installer-1.1.15-martha-20261221"
URL = f"https://github.com/trilex07/TrilexModInstaller/releases/download/{TAG}/{ASSET}"
ARCHIVE = OUT / "release" / ASSET
NAME = "catalog-c5"
README = "runtime/README-MarthaVR.txt"


def digest(data):
    return hashlib.sha256(data).hexdigest().upper()


def check(condition, message):
    if not condition:
        raise ValueError(message)


def write(name, data):
    with (OUT / name).open("x", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, indent=2, ensure_ascii=False)
        f.write("\n")


def catalog(folder):
    envelope = json.loads((OUT / folder / f"{NAME}.signed.json").read_bytes())
    return json.loads(base64.b64decode(envelope["payload"], validate=True))


def martha(data):
    game, = (g for g in data["games"] if g["id"] == "martha")
    module, = game["modules"]
    return game, module


def next_module(old):
    check(old["archiveSha256"] == BASE and old["version"] == "0.1.0-20261221", "Base changed")
    mod = copy.deepcopy(old)
    mod.update(version="0.1.1-20261221", downloadUrl=URL)
    check("MarthaVR 3eb3735 (MIT)" in mod["rightsEvidence"], "Unexpected provenance")
    mod["rightsEvidence"] = mod["rightsEvidence"].replace("MarthaVR 3eb3735 (MIT)", SOURCE)
    files = {f["entry"]: f for f in mod["files"]}
    check(files["runtime/xinput1_3.dll"]["sha256"] == OLD, "Unexpected prior DLL")
    files["runtime/xinput1_3.dll"]["sha256"] = DLL
    files[README]["sha256"] = digest((HERE / "README-MarthaVR.txt").read_bytes())
    ini, = (f["iniValues"] for f in mod["files"] if f["kind"] == "ini")
    check("VR/ForceD3D11" not in ini, "Review defaults")
    ini["VR/ForceD3D11"] = "1"
    return mod


def stage(tested):
    _, old = martha(catalog("base"))
    previous = OUT / "base/martha-vr-core-20261221.zip"
    replace = {"runtime/xinput1_3.dll": tested.read_bytes(),
               README: (HERE / "README-MarthaVR.txt").read_bytes()}
    check(digest(previous.read_bytes()) == BASE and digest(replace["runtime/xinput1_3.dll"]) == DLL, "Build mismatch")
    root = OUT / "stage"
    (root / "runtime").mkdir(parents=True)
    with zipfile.ZipFile(previous) as archive:
        for item in old["files"]:
            if item["kind"] == "ini":
                continue
            data = archive.read(item["entry"])
            check(item["kind"] == "copy" and digest(data) == item["sha256"], item["entry"])
            path = (root / item["entry"]).resolve()
            check(path.is_relative_to(root.resolve()), "Unknown target")
            path.write_bytes(replace.get(item["entry"], data))
    write("previous.json", old)
    write("module.json", next_module(old))


def make(verify):
    mod = json.loads(Path(str(ARCHIVE) + ".module.json").read_bytes())
    check(digest(ARCHIVE.read_bytes()) == mod["archiveSha256"], "Bad archive digest")
    check(ARCHIVE.stat().st_size == mod["downloadBytes"], "Bad archive length")
    with zipfile.ZipFile(ARCHIVE) as archive:
        files = {f["entry"]: f["sha256"] for f in mod["files"] if f["kind"] == "copy"}
        check(sorted(archive.namelist()) == sorted(files), "Unexpected archive entries")
        for entry, sha in files.items():
            check(digest(archive.read(entry)) == sha, entry)
    data = catalog("base")
    check(data["version"] == "1.1.163", "Catalog advanced")
    game, old = martha(data)
    expected = next_module(old)
    for key in ("archiveSha256", "downloadBytes", "expandedBytes"):
        expected[key] = mod[key]
    plain = lambda v: ({k: plain(x) for k, x in v.items() if x is not None} if isinstance(v, dict)
                       else [plain(x) for x in v] if isinstance(v, list) else v)
    check(plain(mod) == plain(expected), "Unexpected package metadata change")
    data["version"] = "1.1.164"
    game["modules"] = [expected]
    if verify:
        check(data == catalog("release"), "Unexpected catalog changes")
    else:
        write(NAME + ".unsigned.json", data)
    print(data["version"], mod["version"], mod["archiveSha256"])


if __name__ == "__main__":
    if len(sys.argv) == 3 and sys.argv[1] == "stage":
        stage(Path(sys.argv[2]))
    elif sys.argv[1:] in (["catalog"], ["verify"]):
        make(sys.argv[1] == "verify")
    else:
        raise SystemExit("stage <tested DLL> | catalog | verify")
