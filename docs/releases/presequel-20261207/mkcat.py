"""Add (or refresh) the Pre-Sequel game in one signed catalog and write the unsigned result.

  python -I mkcat.py BASE.signed.json NEW_VERSION OUTPUT.unsigned.json

BASE must be the catalog that is public at the time of publishing (canonical and
channel 2 are two separate runs). Every other game stays byte-for-byte the same data.
The game uses only Binaries/Win32 targets without executables, so installers 1.1.5 and
1.1.6 accept the catalog and simply do not show it.
"""
import base64
import copy
import json
import sys
from pathlib import Path

OUT = Path(__file__).resolve().parents[3] / "artifacts" / "presequel-20261207"


def main(base_path: str, version: str, output: str) -> None:
    catalog = json.loads(base64.b64decode(json.loads(Path(base_path).read_bytes())["payload"]))
    original = copy.deepcopy(catalog)
    assert tuple(map(int, version.split("."))) > tuple(map(int, original["version"].split("."))), original["version"]
    game = json.loads((OUT / "game.json").read_text(encoding="utf-8"))
    game["modules"] = [json.loads((OUT / "presequel-vr-core-20261207.zip.module.json").read_text(encoding="utf-8-sig"))]
    # The packer writes optional fields as null; the published catalogs omit them.
    game["modules"][0] = {k: v for k, v in game["modules"][0].items() if v is not None}
    game["modules"][0]["files"] = [{k: v for k, v in f.items() if v not in (None, False)} for f in game["modules"][0]["files"]]
    catalog["games"] = [g for g in catalog["games"] if g["id"] != game["id"]] + [game]
    catalog["version"] = version
    assert [g for g in catalog["games"] if g["id"] != game["id"]] == [g for g in original["games"] if g["id"] != game["id"]]
    Path(output).write_text(json.dumps(catalog, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"{original['version']} -> {version}: {[g['id'] for g in catalog['games']]}")


if __name__ == "__main__":
    main(*sys.argv[1:4])
