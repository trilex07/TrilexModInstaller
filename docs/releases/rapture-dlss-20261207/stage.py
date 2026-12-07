"""Rapture VR with the DLSS runtime: the published package plus nvngx_dlss.dll and its licence.

usage (repository root):
  stage.py           -> staging folder and module.json
  stage.py catalog   -> unsigned channel 4 catalog 1.1.68 from live channel 3 (after packing)
"""
import base64, copy, hashlib, json, shutil, sys, zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / "artifacts" / "rapture-dlss-20261207"
PREVIOUS = Path(r"C:\Users\Trilex\vr-mods\installer-1.1.6b-20261205\artifacts\rapture-20261206\rapture-vr-core-20261206.zip")
LIVE_C3 = Path(r"C:\Users\Trilex\vr-mods\installer-1.1.6b-20261205\artifacts\mission-arrow-epic-20261207\new-118\catalog-c3.signed.json")
SDK = Path(r"C:\Users\Trilex\Tiny Tina VR\tools-local\dlss-sdk")
PACKAGE = "rapture-vr-core-20261207.zip"
VERSION = "0.1.0-20261207-dlss"
RELEASE = "https://github.com/trilex07/TrilexModInstaller/releases/download/installer-1.1.11/"
ADDED = (  # entry name, source, sha256 prefix
    ("nvngx_dlss.dll", SDK / "lib/Windows_x86_64/rel/nvngx_dlss.dll", "d00b5b0ab29c3ca1"),
    ("LICENSE-NVIDIA-RTX-SDK.txt", SDK / "LICENSE.txt", "3027f23ca5a46dd9"),
)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def live():
    return json.loads(base64.b64decode(json.loads(LIVE_C3.read_bytes())["payload"]))


def rapture(cat):
    game = next(x for x in cat["games"] if x["id"] == "rapture")
    assert len(game["modules"]) == 1
    return game["modules"][0]


def stage():
    module = rapture(live())
    assert sha(PREVIOUS.read_bytes()).upper() == module["archiveSha256"].upper()
    folder = OUT / "stage"
    if folder.exists():
        shutil.rmtree(folder)
    with zipfile.ZipFile(PREVIOUS) as z:
        z.extractall(folder)
    for name, source, prefix in ADDED:
        data = source.read_bytes()
        assert sha(data).startswith(prefix), name
        (folder / "runtime" / name).write_bytes(data)
        module["files"].append({"path": "Bin64/" + name, "entry": "runtime/" + name,
                                "sha256": sha(data).upper(), "kind": "copy", "ownership": "licensed"})
    module.update(version=VERSION, downloadUrl=RELEASE + PACKAGE, downloadBytes=0, archiveSha256="", expandedBytes=0)
    module["rightsEvidence"] = ("Original Trilex runtime (MIT) and original Trilex panel art; OpenXR loader Apache-2.0 notice "
                                "included; NVIDIA DLSS 310.9 runtime redistributed under the NVIDIA RTX SDKs license with "
                                "its license text; no game binaries or assets.")
    OUT.mkdir(parents=True, exist_ok=True)
    (OUT / "module.json").write_text(json.dumps(module, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print("staged", VERSION, len(module["files"]), "files")


def catalog():
    packed = json.loads((OUT / (PACKAGE + ".module.json")).read_bytes().decode("utf-8-sig"))
    staged = json.loads((OUT / "module.json").read_text(encoding="utf-8"))
    cat = live()
    assert cat["version"] == "1.1.67"
    original = copy.deepcopy(cat)
    module = rapture(cat)
    for key in ("version", "rightsEvidence", "files", "downloadUrl"):
        module[key] = staged[key]
    for key in ("downloadBytes", "archiveSha256", "expandedBytes"):
        module[key] = packed[key]
    cat["version"] = "1.1.68"
    other = lambda c: [g for g in c["games"] if g["id"] != "rapture"]
    assert other(cat) == other(original), "another game changed"
    assert module["files"][:-2] == rapture(original)["files"], "existing Rapture files changed"
    (OUT / "catalog-c4.unsigned.json").write_text(json.dumps(cat, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print("wrote catalog-c4.unsigned.json 1.1.68")


if __name__ == "__main__":
    catalog() if sys.argv[1:] == ["catalog"] else stage()
