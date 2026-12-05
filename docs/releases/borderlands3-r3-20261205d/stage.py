# BL3VR 2026.12.05d: 05c files + R3 change (hold = D-pad wheel only, double-click = weapon wheel), integration 0ab1028.
# variant dlss  -> catalog channel 2 (installer 1.1.6+), from the 05c module (with BL3VR/nvngx_dlss.dll)
# variant plain -> canonical catalog (installer 1.1.5 too), from the 05b module (no DLSS files)
import hashlib, json, shutil, sys
from pathlib import Path
store, variant = sys.argv[1], sys.argv[2]; R = Path(__file__).parent; S = R.parent
DLL = {"steam": ("C:/Users/Trilex/bl3vr-integration-20261204/build/r_int_vis/Release/xinput1_3.dll", "3EDE6716BB90518F"),
       "epic": ("C:/Users/Trilex/bl3vr-integration-20261204/build/r_int_epic/Release/xinput1_3.dll", "03984E76C0B58ADE")}[store]
dll = Path(DLL[0]).read_bytes(); assert hashlib.sha256(dll).hexdigest().upper().startswith(DLL[1])
src = R / "dl" / {"steam": "s", "epic": "e"}[store]          # extracted 05c zip (entries runtime/...)
base = json.loads(((S / "rel1206c" if variant == "dlss" else S / "rel1206") / store / "module.json").read_text(encoding="utf-8"))
old_r3 = ("Both wheels are on R3: hold R3 for the D-pad wheel, keep holding (about\n"
          "1 s) for the weapon wheel, tap R3 to close it. L3 is sprint only.")
new_r3 = ("Hold R3 for the D-pad wheel (backpack, map). Double-click R3 for the weapon\n"
          "wheel, tap R3 to close it. L3 is sprint only.")
readme = (src / "runtime/BL3VR/README-Borderlands3VR.txt").read_text(encoding="utf-8")
assert old_r3 in readme; readme = readme.replace(old_r3, new_r3)
if variant == "plain":
    i = readme.index("\nDLSS / DLAA: this package includes"); readme = readme[:i].rstrip("\n") + "\n"
out = R / f"{store}-{variant}"; stage = out / "stage"
if stage.exists(): shutil.rmtree(stage)
for f in base["files"]:
    if f["kind"] != "copy": continue
    name = f["entry"]
    data = dll if name == "runtime/xinput1_3.dll" else readme.encode("utf-8") if name.endswith("README-Borderlands3VR.txt") else (src / name).read_bytes()
    t = stage / name; t.parent.mkdir(parents=True, exist_ok=True); t.write_bytes(data)
    f["sha256"] = hashlib.sha256(data).hexdigest()
ini = [f for f in base["files"] if f["kind"] == "ini"][0]["iniValues"]
assert ini == json.loads((S / "rel1206c/inivalues.json").read_text())
sfx = "steam" if store == "steam" else "epic-preview"
tag = "dlss-" if variant == "dlss" else ""
base["version"] = f"2026.12.05d-{tag}{sfx}"
pkg = f"borderlands3-vr-{store}-20261205d{'' if variant == 'dlss' else '-nodlss'}.zip"
base["downloadUrl"] = "https://github.com/trilex07/TrilexModInstaller/releases/download/installer-1.1.6/" + pkg
base["downloadBytes"] = 0; base["archiveSha256"] = ""; base["expandedBytes"] = 0
(out / "module.json").write_text(json.dumps(base, indent=2) + "\n", encoding="utf-8")
print(store, variant, base["version"], pkg, len(base["files"]), "files")
