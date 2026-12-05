import json
from pathlib import Path
R = Path(__file__).parent; S = R.parent
def build(src, ver, prev, steam, epic, out):
    c = json.loads(src.read_bytes()); g = [g for g in c["games"] if g["id"] == "borderlands3"][0]
    ms = json.loads((R / steam).read_bytes()); me = json.loads((R / epic).read_bytes())
    assert [m["version"] for m in g["modules"]] == [prev[0]]
    g["modules"] = [ms]
    for p in g["buildProfiles"]:
        if p["id"] == "steam": assert p["modules"][0]["version"] == prev[0]; p["modules"] = [ms]
        elif p["id"] == "epic": assert p["modules"][0]["version"] == prev[1]; p["modules"] = [me]
    c["version"] = ver
    (R / out).write_text(json.dumps(c, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(out, [(p["id"], p["modules"][0]["version"]) for p in g["buildProfiles"]])
build(S / "rel1206/catalog-1.1.43.unsigned.json", "1.1.45", ("2026.12.05b-steam", "2026.12.05b-epic-preview"),
      "borderlands3-vr-steam-20261205d-nodlss.zip.module.json", "borderlands3-vr-epic-20261205d-nodlss.zip.module.json", "catalog-1.1.45.unsigned.json")
build(S / "rel1206c/catalog-c2-1.1.44.unsigned.json", "1.1.46", ("2026.12.05c-dlss-steam", "2026.12.05c-dlss-epic-preview"),
      "borderlands3-vr-steam-20261205d.zip.module.json", "borderlands3-vr-epic-20261205d.zip.module.json", "catalog-c2-1.1.46.unsigned.json")
