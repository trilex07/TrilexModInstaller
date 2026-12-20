"""Prepare the signed-catalog module inputs from the published original and tested DLL."""
import hashlib
import json
from pathlib import Path
import sys
import zipfile

HERE = Path(__file__).resolve().parent
OUT = HERE.parents[2] / "artifacts" / HERE.name
DLL = "7D614FD341016C6CDCEE7C4850C22C6E08EBE1DD205255EC20FB4CA30BEED59A"
BASE = "7A953922174B4E752A63A851B6FCA916901994E585B23882F4F42F2B12AC896B"
TAG = "installer-1.1.14-trepang2-20261220"


def digest(data):
    return hashlib.sha256(data).hexdigest().upper()


def stage(previous, tested):
    dll = tested.read_bytes()
    if digest(previous.read_bytes()) != BASE or digest(dll) != DLL:
        raise ValueError("Unexpected base archive or mod build")
    mod = json.loads(Path(str(previous) + ".module.json").read_bytes().decode("utf-8-sig"))
    mod["version"] = "0.2.0-20261220"
    mod["downloadUrl"] = f"https://github.com/trilex07/TrilexModInstaller/releases/download/{TAG}/trepang2-vr-core-20261220.zip"
    out = OUT / "stage" / "runtime"
    out.mkdir(parents=True, exist_ok=False)
    with zipfile.ZipFile(previous) as archive:
        for item in mod["files"]:
            if item["kind"] == "ini":
                item["iniValues"] = json.loads((HERE / "inivalues.json").read_text())
                continue
            data = archive.read(item["entry"])
            name = Path(item["entry"]).name
            if digest(data) != item["sha256"].upper():
                raise ValueError(name)
            if name == "xinput1_3.dll":
                data = dll
            elif name == "README-Trepang2VR.txt":
                text = data.decode("utf-8").replace("2026-12-07", "2026-12-20")
                text = text.replace("FEATURES (PREVIEW)", "New installations use Foveated DLAA (25%) and TXRFG Auto.\r\n\r\nFEATURES (PREVIEW)")
                text = text.replace("recenter view", "recenter while stationary, dropkick during a sprint jump")
                data = text.encode("utf-8")
            item["sha256"] = digest(data)
            (out / name).write_bytes(data)
    (OUT / "module.json").write_text(json.dumps(mod, indent=2) + "\n")


if __name__ == "__main__":
    stage(Path(sys.argv[1]), Path(sys.argv[2]))
