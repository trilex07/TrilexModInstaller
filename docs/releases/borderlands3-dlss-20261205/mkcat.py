import json
from pathlib import Path
R = Path(__file__).parent
c = json.loads((R.parent/"rel1206/catalog-1.1.43.unsigned.json").read_bytes()); assert c["version"] == "1.1.43"
ms = json.loads((R/"borderlands3-vr-steam-20261205c.zip.module.json").read_bytes())
me = json.loads((R/"borderlands3-vr-epic-20261205c.zip.module.json").read_bytes())
g = [g for g in c["games"] if g["id"] == "borderlands3"][0]
assert [m["version"] for m in g["modules"]] == ["2026.12.05b-steam"]
g["modules"] = [ms]
for p in g["buildProfiles"]:
    if p["id"] == "steam": assert p["modules"][0]["version"] == "2026.12.05b-steam"; p["modules"] = [ms]
    elif p["id"] == "epic": assert p["modules"][0]["version"] == "2026.12.05b-epic-preview"; p["modules"] = [me]
c["version"] = "1.1.44"
(R/"catalog-c2-1.1.44.unsigned.json").write_text(json.dumps(c, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
print([(p["id"], p["modules"][0]["version"]) for p in g["buildProfiles"]])
