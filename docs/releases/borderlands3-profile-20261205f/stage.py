# BL3VR 2026.12.05f: 05e files + ship-profile cleanup (integration dca5e53):
# vehicle diagnostics and startup trace off, XrOptProfile=0 (Recommended = owner's frame-gen profile).
# variant dlss -> catalog channel 2 (installer 1.1.6+); plain -> canonical catalog (installer 1.1.5 too)
import hashlib, json, shutil, sys
from pathlib import Path
store, variant = sys.argv[1], sys.argv[2]; R = Path(__file__).parent; S = R.parent
DLL = {"steam": ("C:/Users/Trilex/bl3vr-integration-20261204/build/r_int_vis/Release/xinput1_3.dll", "E64F6923FF2D4F70"),
       "epic": ("C:/Users/Trilex/bl3vr-integration-20261204/build/r_int_epic/Release/xinput1_3.dll", "E50E04353135C22B")}[store]
dll = Path(DLL[0]).read_bytes(); assert hashlib.sha256(dll).hexdigest().upper().startswith(DLL[1])
src = R / "dl" / f"x-borderlands3-vr-{store}-20261205e{'' if variant == 'dlss' else '-nodlss'}"
base = json.loads((S / "rel1206d" / f"{store}-{variant}" / "module.json").read_text(encoding="utf-8"))
out = R / f"{store}-{variant}"; stage = out / "stage"
if stage.exists(): shutil.rmtree(stage)
for f in base["files"]:
    if f["kind"] != "copy": continue
    name = f["entry"]
    data = dll if name == "runtime/xinput1_3.dll" else (src / name).read_bytes()
    t = stage / name; t.parent.mkdir(parents=True, exist_ok=True); t.write_bytes(data)
    f["sha256"] = hashlib.sha256(data).hexdigest()
ini = [f for f in base["files"] if f["kind"] == "ini"][0]
new = json.loads((S / "inivalues-05f.json").read_text())
old = ini["iniValues"]; assert set(old) == set(new), set(old) ^ set(new)
print("ini changes:", {k: (old[k], new[k]) for k in new if old[k] != new[k]})
ini["iniValues"] = new
sfx = "steam" if store == "steam" else "epic-preview"
tag = "dlss-" if variant == "dlss" else ""
base["version"] = f"2026.12.05f-{tag}{sfx}"
pkg = f"borderlands3-vr-{store}-20261205f{'' if variant == 'dlss' else '-nodlss'}.zip"
base["downloadUrl"] = "https://github.com/trilex07/TrilexModInstaller/releases/download/installer-1.1.6/" + pkg
base["downloadBytes"] = 0; base["archiveSha256"] = ""; base["expandedBytes"] = 0
(out / "module.json").write_text(json.dumps(base, indent=2) + "\n", encoding="utf-8")
print(store, variant, base["version"], pkg, len(base["files"]), "files")
