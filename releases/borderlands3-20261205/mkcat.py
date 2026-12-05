import json, base64, sys
from pathlib import Path
R = Path(sys.argv[1])
c = json.load(open(R.parent / "rel/cat-1.1.40.json", encoding="utf-8"))
assert c["version"] == "1.1.40"
m = json.loads((R / "borderlands3-vr-steam-20261205.zip.module.json").read_bytes())
g = [g for g in c["games"] if g["id"] == "borderlands3"][0]
old = g["modules"][0]["version"]; assert old == "2026.11.29-steam-t2", old
g["modules"] = [m]
st = [p for p in g["buildProfiles"] if p["id"] == "steam"][0]
assert st["modules"][0]["version"] == old
st["modules"] = [m]
c["version"] = "1.1.41"
(R / "catalog-1.1.41.unsigned.json").write_text(json.dumps(c, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
print({k: v for k, v in m.items() if k != "files"})
print([p["modules"][0]["version"] for p in g["buildProfiles"]])
