import json, sys
from pathlib import Path
R = Path(sys.argv[1])
c = json.loads((R.parent / "rel1205/catalog-1.1.41.unsigned.json").read_bytes())
assert c["version"] == "1.1.41"
m = json.loads((R / "borderlands3-vr-epic-20261205.zip.module.json").read_bytes())
g = [g for g in c["games"] if g["id"] == "borderlands3"][0]
ep = [p for p in g["buildProfiles"] if p["id"] == "epic"][0]
assert ep["modules"][0]["version"] == "2026.11.29-epic-t2"
ep["modules"] = [m]
assert all(x["version"] != "2026.11.29-epic-t2" for x in g["modules"])
c["version"] = "1.1.42"
(R / "catalog-1.1.42.unsigned.json").write_text(json.dumps(c, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
print([(p["id"], p["modules"][0]["version"]) for p in g["buildProfiles"]], [x["version"] for x in g["modules"]])
