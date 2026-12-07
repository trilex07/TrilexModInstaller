"""Wonderlands Epic mission arrow: the live Epic package with only runtime/xinput1_3.dll replaced.

usage: stage.py            -> staging folder and module.json
       stage.py catalogs   -> unsigned catalogs 1.1.63 / c2 1.1.64 (after packing)
"""
import base64, copy, hashlib, json, shutil, sys, zipfile
from pathlib import Path

REPO = Path(r"C:\Users\Trilex\vr-mods\installer-1.1.6b-20261205")
OUT = REPO / "artifacts" / "mission-arrow-epic-20261207"
BEFORE = OUT / "public-before"
PREVIOUS = BEFORE / "wonderlands-vr-epic-wheel-20261125.zip"
PACKAGE = "wonderlands-vr-epic-wheel-20261207.zip"
VERSION = "1.1.5-20261207"
RELEASE = "https://github.com/trilex07/TrilexModInstaller/releases/download/installer-1.1.7/"
DLL = Path(r"C:\Users\Trilex\Tiny Tina VR\tools-local\epic-wheel-arm-20261125\build\Release\xinput1_3.dll")
DLL_SHA = "e9deb827d405d8ba"  # commit 057100e


def sha(data):
    return hashlib.sha256(data).hexdigest()


def live(name):
    return json.loads(base64.b64decode(json.loads((BEFORE / name).read_bytes())["payload"]))


def epic_profile(cat):
    game = next(x for x in cat["games"] if x["id"] == "wonderlands")
    profile = next(x for x in game["buildProfiles"] if x["id"] == "epic")
    assert len(profile["modules"]) == 1
    return profile


def stage():
    module = copy.deepcopy(epic_profile(live("catalog.signed.json"))["modules"][0])
    assert sha(PREVIOUS.read_bytes()).upper() == module["archiveSha256"].upper()
    dll = DLL.read_bytes()
    assert sha(dll).startswith(DLL_SHA), sha(dll)
    folder = OUT / "stage"
    if folder.exists():
        shutil.rmtree(folder)
    with zipfile.ZipFile(PREVIOUS) as z:
        z.extractall(folder)
    swapped = 0
    for f in module["files"]:
        if f["kind"] != "copy":
            continue
        assert sha((folder / f["entry"]).read_bytes()) == f["sha256"].lower(), f["entry"]
        if f["entry"] == "runtime/xinput1_3.dll":
            (folder / f["entry"]).write_bytes(dll)
            f["sha256"] = sha(dll).upper() if f["sha256"].isupper() else sha(dll)
            swapped += 1
    assert swapped == 1
    module.update(version=VERSION, downloadUrl=RELEASE + PACKAGE, downloadBytes=0, archiveSha256="", expandedBytes=0)
    (OUT / "module.json").write_text(json.dumps(module, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print("staged", VERSION, PACKAGE)


def catalogs():
    packed = json.loads((OUT / (PACKAGE + ".module.json")).read_bytes().decode("utf-8-sig"))
    for name, old, new, out in (
            ("catalog.signed.json", "1.1.61", "1.1.63", "catalog-1.1.63.unsigned.json"),
            ("catalog-c2.signed.json", "1.1.62", "1.1.64", "catalog-c2-1.1.64.unsigned.json")):
        cat = live(name)
        assert cat["version"] == old, cat["version"]
        original = copy.deepcopy(cat)
        # Keep the live module's shape; take only the new values from the packed one.
        module = epic_profile(cat)["modules"][0]
        for k in ("version", "downloadUrl", "downloadBytes", "archiveSha256", "expandedBytes"):
            module[k] = packed[k]
        dll = next(f for f in packed["files"] if f.get("entry") == "runtime/xinput1_3.dll")
        next(f for f in module["files"] if f.get("entry") == "runtime/xinput1_3.dll")["sha256"] = dll["sha256"]
        cat["version"] = new
        # Audit: apart from the catalog version, only the Epic module changed, and in it only these fields.
        def strip(c):
            c = copy.deepcopy(c)
            c["version"] = ""
            m = epic_profile(c)["modules"][0]
            for k in ("version", "downloadUrl", "downloadBytes", "archiveSha256", "expandedBytes"):
                m.pop(k, None)
            for f in m["files"]:
                if f.get("entry") == "runtime/xinput1_3.dll":
                    f.pop("sha256", None)
            return c
        assert strip(cat) == strip(original), "unexpected catalog change"
        (OUT / out).write_text(json.dumps(cat, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        print("wrote", out, old, "->", new)


if __name__ == "__main__":
    catalogs() if sys.argv[1:] == ["catalogs"] else stage()
