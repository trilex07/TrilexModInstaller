"""Mission arrow packages: each live package with only runtime/xinput1_3.dll replaced.

usage: stage.py            -> staging folders and module.json files
       stage.py catalogs   -> unsigned catalogs 1.1.61 / c2 1.1.62 (after packing)
"""
import base64, copy, hashlib, json, shutil, sys, zipfile
from pathlib import Path

REPO = Path(r"C:\Users\Trilex\vr-mods\installer-1.1.6b-20261205")
OUT = REPO / "artifacts" / "mission-arrow-20261207"
BEFORE = OUT / "public-before"
WVR_BEFORE = REPO / "artifacts" / "wonderlands-20261207" / "wonderlands-vr-steam-fg-20261207.zip"
BL3 = Path(r"C:\Users\Trilex\bl3vr-player-fixes-20261205\build")
RELEASE = "https://github.com/trilex07/TrilexModInstaller/releases/download/installer-1.1.7/"
DLLS = {  # commit 7ef401e (BL3), 10669b8 (Wonderlands)
    "steam": (BL3 / "Release" / "xinput1_3.dll", "5c5daa32379ad6ea"),
    "epic": (BL3 / "r_arrow_epic" / "Release" / "xinput1_3.dll", "8375d9f01ffb60cb"),
    "wonderlands": (Path(r"D:\projekty\wonderlands-dlaa-presenter-1205\build\Release\xinput1_3.dll"), "dd637f09acf208e1"),
}
# key -> (catalog file, game, profile, previous zip, new zip, new version, dll)
PACKAGES = {}
for store in ("steam", "epic"):
    for dlss in (False, True):
        tail = "" if dlss else "-nodlss"
        version = f"2026.12.07c-{'dlss-' if dlss else ''}{'steam' if store == 'steam' else 'epic-preview'}"
        PACKAGES[f"bl3-{store}{tail}"] = (
            "catalog-c2.signed.json" if dlss else "catalog.signed.json", "borderlands3", store,
            BEFORE / f"borderlands3-vr-{store}-20261207b{tail}.zip",
            f"borderlands3-vr-{store}-20261207c{tail}.zip", version, store)
PACKAGES["wonderlands"] = ("catalog.signed.json", "wonderlands", "steam", WVR_BEFORE,
                           "wonderlands-vr-steam-fg-20261207b.zip", "1.1.6-20261207b", "wonderlands")


def sha(data):
    return hashlib.sha256(data).hexdigest()


def live(name):
    return json.loads(base64.b64decode(json.loads((BEFORE / name).read_bytes())["payload"]))


def module_of(cat, game, profile):
    g = next(x for x in cat["games"] if x["id"] == game)
    p = next(x for x in g["buildProfiles"] if x["id"] == profile)
    assert len(p["modules"]) == 1
    return p["modules"][0]


def stage():
    for key, (catalog, game, profile, previous, package, version, dll_key) in PACKAGES.items():
        module = copy.deepcopy(module_of(live(catalog), game, profile))
        assert sha(previous.read_bytes()).upper() == module["archiveSha256"].upper(), previous.name
        path, prefix = DLLS[dll_key]
        dll = path.read_bytes()
        assert sha(dll).startswith(prefix), (key, sha(dll))
        folder = OUT / key / "stage"
        if folder.exists():
            shutil.rmtree(folder)
        with zipfile.ZipFile(previous) as z:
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
        assert swapped == 1, key
        module["version"] = version
        module["downloadUrl"] = RELEASE + package
        module["downloadBytes"] = 0
        module["archiveSha256"] = ""
        module["expandedBytes"] = 0
        (OUT / key / "module.json").write_text(json.dumps(module, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        print("staged", key, version, package)


def catalogs():
    packed = {k: json.loads((OUT / v[4]).with_name(v[4] + ".module.json").read_bytes().decode("utf-8-sig"))
              for k, v in PACKAGES.items()}
    for name, old, new, tail, out in (
            ("catalog.signed.json", "1.1.59", "1.1.61", "-nodlss", "catalog-1.1.61.unsigned.json"),
            ("catalog-c2.signed.json", "1.1.60", "1.1.62", "", "catalog-c2-1.1.62.unsigned.json")):
        cat = live(name)
        assert cat["version"] == old, cat["version"]
        original = copy.deepcopy(cat)
        for game, modules in (("borderlands3", {"steam": packed[f"bl3-steam{tail}"], "epic": packed[f"bl3-epic{tail}"]}),
                              ("wonderlands", {"steam": packed["wonderlands"]})):
            g = next(x for x in cat["games"] if x["id"] == game)
            assert g["modules"] == [module_of(original, game, "steam")], game
            g["modules"] = [copy.deepcopy(modules["steam"])]
            for p in g["buildProfiles"]:
                if p["id"] in modules:
                    p["modules"] = [copy.deepcopy(modules[p["id"]])]
        cat["version"] = new
        # Audit: only versions, URLs, sizes, hashes and the DLL entry changed.
        def strip(c):
            c = copy.deepcopy(c)
            c["version"] = ""
            for g in c["games"]:
                for m in g["modules"] + [m for p in g.get("buildProfiles", []) for m in p["modules"]]:
                    if g["id"] in ("borderlands3", "wonderlands"):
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
