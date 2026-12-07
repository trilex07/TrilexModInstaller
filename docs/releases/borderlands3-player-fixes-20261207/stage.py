# BL3VR 2026.12.07: 05f files + player-fix DLL (integration 8d16885): trigger-hold reload assist,
# left Menu tap=ECHO/hold=pause, recenter reseeds rigid yaw + headset-return recenter, DLSS status text.
import hashlib, json, shutil, sys, zipfile
from pathlib import Path
store, variant = sys.argv[1], sys.argv[2]; R = Path(__file__).parent; P = R.parent / "rel1206f"
DLL = {"steam": ("C:/Users/Trilex/bl3vr-integration-20261204/build/r_int_vis/Release/xinput1_3.dll", "9CEF52937C3D4730"),
       "epic": ("C:/Users/Trilex/bl3vr-integration-20261204/build/r_int_epic/Release/xinput1_3.dll", "15B9351C0B82A83D")}[store]
dll = Path(DLL[0]).read_bytes(); assert hashlib.sha256(dll).hexdigest().upper().startswith(DLL[1])
old = f"borderlands3-vr-{store}-20261205f{'' if variant == 'dlss' else '-nodlss'}"
base = json.loads((P / f"{old}.zip.module.json").read_text(encoding="utf-8"))
out = R / f"{store}-{variant}"; stage = out / "stage"
if stage.exists(): shutil.rmtree(stage)
z = zipfile.ZipFile(R / "dl" / f"{old}.zip")
for f in base["files"]:
    if f["kind"] != "copy": continue
    name = f["entry"]
    data = dll if name == "runtime/xinput1_3.dll" else z.read(name)
    if name != "runtime/xinput1_3.dll": assert hashlib.sha256(data).hexdigest().lower() == f["sha256"].lower(), name
    t = stage / name; t.parent.mkdir(parents=True, exist_ok=True); t.write_bytes(data)
    f["sha256"] = hashlib.sha256(data).hexdigest()
sfx = "steam" if store == "steam" else "epic-preview"
tag = "dlss-" if variant == "dlss" else ""
base["version"] = f"2026.12.07-{tag}{sfx}"
pkg = f"borderlands3-vr-{store}-20261207{'' if variant == 'dlss' else '-nodlss'}.zip"
base["downloadUrl"] = "https://github.com/trilex07/TrilexModInstaller/releases/download/installer-1.1.6/" + pkg
base["downloadBytes"] = 0; base["archiveSha256"] = ""; base["expandedBytes"] = 0
(out / "module.json").write_text(json.dumps(base, indent=2) + "\n", encoding="utf-8")
print(store, variant, base["version"], pkg, len(base["files"]), "files")
