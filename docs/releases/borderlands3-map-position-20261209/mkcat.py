# Catalogs for 2026.12.09 from live installer-1.1.12 catalogs: replace only the Borderlands 3 modules
# (nodlss in the canonical catalog, DLSS in c2/c3/c4) and bump each version.
import base64, json
from pathlib import Path
R = Path(__file__).parent
PLAN = {"catalog.signed.json": ("1.1.97", "-nodlss", "catalog-1.1.97"),
        "catalog-c2.signed.json": ("1.1.98", "", "catalog-c2-1.1.98"),
        "catalog-c3.signed.json": ("1.1.99", "", "catalog-c3-1.1.99"),
        "catalog-c4.signed.json": ("1.1.100", "", "catalog-c4-1.1.100")}
for name, (ver, tail, out) in PLAN.items():
    cat = json.loads(base64.b64decode(json.load(open(R / "live" / name))["payload"]))
    old = cat["version"]
    g = next(x for x in cat["games"] if x["id"] == "borderlands3")
    for p in g["buildProfiles"]:
        assert len(p["modules"]) == 1 and "20261207e" in p["modules"][0]["downloadUrl"]
        p["modules"][0] = json.loads((R / f"borderlands3-vr-{p['id']}-20261209{tail}.zip.module.json").read_text(encoding="utf-8"))
    cat["version"] = ver
    (R / f"{out}.unsigned.json").write_text(json.dumps(cat, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(name, old, "->", ver)
