"""Run after verifying all four base signatures with Trilex.Installer.Tools."""
from pathlib import Path
import base64
import hashlib
import json

root = Path("artifacts/trepang2-20261220")
archive = root / "trepang2-vr-core-20261220.zip"
module = json.loads(Path(str(archive)+".module.json").read_bytes())
assert hashlib.sha256(archive.read_bytes()).hexdigest().upper() == module["archiveSha256"]
for channel in range(1,5):
    name = "catalog" if channel == 1 else f"catalog-c{channel}"
    signed = json.loads((root / "base" / f"{name}.signed.json").read_bytes())
    catalog = json.loads(base64.b64decode(signed["payload"]))
    assert catalog["version"] == f"1.1.{144+channel}"
    catalog["version"] = f"1.1.{148+channel}"
    matches = [game for game in catalog["games"] if game["id"] == "trepang2"]
    if channel >= 3:
        game, = matches
        previous, = game["modules"]
        assert previous["archiveSha256"] == "7A953922174B4E752A63A851B6FCA916901994E585B23882F4F42F2B12AC896B"
        assert previous["id"] == module["id"] == "vr-core"
        game["modules"] = [module]
    else:
        assert not matches
    (root / f"{name}.unsigned.json").write_text(json.dumps(catalog,indent=2,ensure_ascii=False),encoding="utf-8")
