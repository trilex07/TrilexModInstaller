# BL3VR 2026.12.07d: live 2026.12.07c packages (mission arrow) with only runtime/xinput1_3.dll replaced
# (integration codex/controls-release-20261207 = 7ef401e mission arrow + BWeaponButton) and
# Experimental/BWeaponButton=1 added to the shipped profile. Sim trial-257 PASS, merged smoke trial-258.
import base64, copy, hashlib, json, shutil, sys, zipfile
from pathlib import Path
R = Path(__file__).parent
DLL = {"steam": ("C:/Users/Trilex/bl3vr-integration-20261204/build/r_int_vis/Release/xinput1_3.dll", "a7bf61b548434ed3"),
       "epic": ("C:/Users/Trilex/bl3vr-integration-20261204/build/r_int_epic/Release/xinput1_3.dll", "6e44e02f1a801acb")}
REL = "https://github.com/trilex07/TrilexModInstaller/releases/download/installer-1.1.12/"
sha = lambda b: hashlib.sha256(b).hexdigest()
def live(n): return json.loads(base64.b64decode(json.load(open(R / "live" / n))["payload"]))
def module_of(cat, store):
    g = next(x for x in cat["games"] if x["id"] == "borderlands3")
    p = next(x for x in g["buildProfiles"] if x["id"] == store)
    assert len(p["modules"]) == 1
    return p["modules"][0]
for store in ("steam", "epic"):
    dll = Path(DLL[store][0]).read_bytes(); assert sha(dll).startswith(DLL[store][1]), store
    for dlss in (True, False):
        tail = "" if dlss else "-nodlss"
        m = copy.deepcopy(module_of(live("catalog-c2.signed.json" if dlss else "catalog.signed.json"), store))
        prev = R / "dl" / f"borderlands3-vr-{store}-20261207c{tail}.zip"
        assert m["downloadUrl"].endswith(prev.name), m["downloadUrl"]
        assert sha(prev.read_bytes()).upper() == m["archiveSha256"].upper(), prev.name
        stage = R / f"{store}{tail}" / "stage"
        if stage.exists(): shutil.rmtree(stage)
        z = zipfile.ZipFile(prev); swapped = 0
        for f in m["files"]:
            if f["kind"] != "copy": continue
            data = z.read(f["entry"]); assert sha(data) == f["sha256"].lower(), f["entry"]
            if f["entry"] == "runtime/xinput1_3.dll":
                data = dll; swapped += 1
                f["sha256"] = sha(dll).upper() if f["sha256"].isupper() else sha(dll)
            t = stage / f["entry"]; t.parent.mkdir(parents=True, exist_ok=True); t.write_bytes(data)
        assert swapped == 1
        ini = [f for f in m["files"] if f["kind"] == "ini"]; assert len(ini) == 1
        assert "Experimental/BWeaponButton" not in ini[0]["iniValues"]
        assert ini[0]["iniValues"].get("Experimental/WeaponWheel") == "1"
        ini[0]["iniValues"]["Experimental/BWeaponButton"] = "1"
        m["version"] = f"2026.12.07d-{'dlss-' if dlss else ''}{'steam' if store == 'steam' else 'epic-preview'}"
        pkg = f"borderlands3-vr-{store}-20261207d{tail}.zip"
        m["downloadUrl"] = REL + pkg; m["downloadBytes"] = 0; m["archiveSha256"] = ""; m["expandedBytes"] = 0
        (R / f"{store}{tail}" / "module.json").write_text(json.dumps(m, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        print("staged", store, tail or "dlss", m["version"], pkg)
