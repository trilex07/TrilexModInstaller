"""Build unsigned canonical (1.1.53) and channel-2 (1.1.54) catalogs with the updated Wonderlands Steam module."""
import base64, copy, json
from pathlib import Path

ROOT = Path(r"C:\Users\Trilex\vr-mods\installer-1.1.6b-20261205")
OUT = ROOT / "artifacts" / "wonderlands-20261207"
PUB = OUT / "public-before"

def update(signed, prevVer, newVer, packed, outPath):
    cat = json.loads(base64.b64decode(json.loads(signed.read_bytes())["payload"]))
    assert cat["version"] == prevVer, cat["version"]
    orig = copy.deepcopy(cat)
    g = [x for x in cat["games"] if x["id"] == "wonderlands"][0]
    steam = [p for p in g["buildProfiles"] if p["id"] == "steam"][0]
    assert [m["version"] for m in g["modules"]] == ["1.1.5-20261125"] and g["modules"] == steam["modules"]
    g["modules"] = [copy.deepcopy(packed)]
    steam["modules"] = [copy.deepcopy(packed)]
    cat["version"] = newVer
    # Audit: every other game, the Epic profile and every other Wonderlands field stay identical.
    assert [x for x in cat["games"] if x["id"] != "wonderlands"] == [x for x in orig["games"] if x["id"] != "wonderlands"]
    go = [x for x in orig["games"] if x["id"] == "wonderlands"][0]
    assert {k: v for k, v in g.items() if k not in ("modules", "buildProfiles")} == {k: v for k, v in go.items() if k not in ("modules", "buildProfiles")}
    assert [p for p in g["buildProfiles"] if p["id"] != "steam"] == [p for p in go["buildProfiles"] if p["id"] != "steam"]
    so = [p for p in go["buildProfiles"] if p["id"] == "steam"][0]
    assert {k: v for k, v in steam.items() if k != "modules"} == {k: v for k, v in so.items() if k != "modules"}
    outPath.write_text(json.dumps(cat, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"wrote {outPath.name}: {prevVer} -> {newVer}, wonderlands steam = {packed['version']}")

packed = json.loads((OUT / "wonderlands-vr-steam-fg-20261207.zip.module.json").read_bytes().decode("utf-8-sig"))
update(PUB / "catalog.signed.json", "1.1.51", "1.1.53", packed, OUT / "catalog-1.1.53.unsigned.json")
update(PUB / "catalog-c2.signed.json", "1.1.52", "1.1.54", packed, OUT / "catalog-c2-1.1.54.unsigned.json")
