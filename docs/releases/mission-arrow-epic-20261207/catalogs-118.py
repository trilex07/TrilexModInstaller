"""Move the Wonderlands Epic arrow module into the live installer 1.1.8 catalogs.

Reads live-118/*.signed.json and the packed module; writes unsigned 1.1.65 (canonical),
1.1.66 (c2) and 1.1.67 (c3). Nothing but the catalog version and the Epic module changes.
"""
import base64, copy, json
from pathlib import Path

OUT = Path(r"C:\Users\Trilex\vr-mods\installer-1.1.6b-20261205\artifacts\mission-arrow-epic-20261207")
packed = json.loads((OUT / "wonderlands-vr-epic-wheel-20261207.zip.module.json").read_bytes().decode("utf-8-sig"))
FIELDS = ("version", "downloadUrl", "downloadBytes", "archiveSha256", "expandedBytes")


def epic_module(cat):
    game = next(x for x in cat["games"] if x["id"] == "wonderlands")
    profile = next(x for x in game["buildProfiles"] if x["id"] == "epic")
    assert len(profile["modules"]) == 1
    return profile["modules"][0]


def dll_entry(module):
    return next(f for f in module["files"] if f.get("entry") == "runtime/xinput1_3.dll")


def strip(cat):
    cat = copy.deepcopy(cat)
    cat["version"] = ""
    module = epic_module(cat)
    for k in FIELDS:
        module.pop(k)
    dll_entry(module).pop("sha256")
    return cat


for name, old, new in (("catalog", "1.1.61", "1.1.65"), ("catalog-c2", "1.1.62", "1.1.66"),
                       ("catalog-c3", "1.1.63", "1.1.67")):
    live = json.loads(base64.b64decode(json.loads((OUT / "live-118" / f"{name}.signed.json").read_bytes())["payload"]))
    assert live["version"] == old and epic_module(live)["version"] == "1.1.5-20261125", (name, live["version"])
    cat = copy.deepcopy(live)
    module = epic_module(cat)
    for k in FIELDS:
        module[k] = packed[k]
    dll_entry(module)["sha256"] = dll_entry(packed)["sha256"]
    cat["version"] = new
    assert strip(cat) == strip(live), "unexpected catalog change"
    (OUT / "new-118" / f"{name}.unsigned.json").write_text(json.dumps(cat, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print("wrote", name, old, "->", new)
