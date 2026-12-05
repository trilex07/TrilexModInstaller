import json
from pathlib import Path
R = Path(__file__).parent
c = json.loads((R.parent/"rel1205e/catalog-1.1.42.unsigned.json").read_bytes()); assert c["version"] == "1.1.42"
ms = json.loads((R/"borderlands3-vr-steam-20261205b.zip.module.json").read_bytes())
me = json.loads((R/"borderlands3-vr-epic-20261205b.zip.module.json").read_bytes())
g = [g for g in c["games"] if g["id"] == "borderlands3"][0]
assert [m["version"] for m in g["modules"]] == ["2026.12.05-steam"], [m["version"] for m in g["modules"]]
g["modules"] = [ms]
for p in g["buildProfiles"]:
    old = p["modules"][0]["version"]
    if p["id"] == "steam": assert old == "2026.12.05-steam"; p["modules"] = [ms]
    elif p["id"] == "epic": assert old == "2026.12.05-epic-preview"; p["modules"] = [me]
c["version"] = "1.1.43"
(R/"catalog-1.1.43.unsigned.json").write_text(json.dumps(c, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
print([(p["id"], p["modules"][0]["version"]) for p in g["buildProfiles"]], [x["version"] for x in g["modules"]])
