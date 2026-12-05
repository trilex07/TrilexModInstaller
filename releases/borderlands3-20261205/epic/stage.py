import hashlib, json, shutil, sys
from pathlib import Path
S = Path(sys.argv[1]); out = Path(sys.argv[2])
BIN = "OakGame/Binaries/Win64/"
MOD = Path("C:/Users/Trilex/bl3vr-integration-20261204")
T2 = S / "t2dl/x/runtime"
PKG = "borderlands3-vr-epic-20261205.zip"
DLL = MOD / "build/r_int_epic/Release/xinput1_3.dll"
assert hashlib.sha256(DLL.read_bytes()).hexdigest().upper().startswith("667BEA319D45FB68")
stage = out / "stage"
if stage.exists(): shutil.rmtree(stage)
files = []
def add(rel, data, own, before=None):
    entry = "runtime/" + rel; t = stage / entry
    t.parent.mkdir(parents=True, exist_ok=True); t.write_bytes(data)
    row = dict(path=BIN + rel, entry=entry, sha256=hashlib.sha256(data).hexdigest(), kind="copy", ownership=own)
    if before: row["beforeSha256"] = before
    files.append(row)
add("xinput1_3.dll", DLL.read_bytes(), "mod-authored", "666aaea137fab4b1ec9f86d8cc28c438ed7cba9d27334bcadef405447c0e64b8")
for n in ("openxr_loader.dll", "LICENSE-OpenXR.txt", "LICENSE-MinHook.txt", "LICENSE-TXFG.txt"):
    add("BL3VR/" + n, (T2 / "BL3VR" / n).read_bytes(), "licensed")
add("BL3VR/README-Borderlands3VR.txt", (out / "README-Borderlands3VR.txt").read_bytes(), "mod-authored")
arts = sorted((MOD / "assets/vrui").glob("*.png"))
for a in arts: add("vrui/" + a.name, a.read_bytes(), "mod-authored")
vals = json.load(open(out / "inivalues.json"))
files.append(dict(path=BIN + "Borderlands3VR.ini", entry="", sha256="", kind="ini", ownership="mod-authored", iniValues=vals))
module = dict(id="vr-core", labels={"en": "Borderlands 3 VR (Epic preview)", "pl": "Borderlands 3 VR (Epic, wersja testowa)"},
    version="2026.12.05-epic-preview", state="stable", required=True, dependencies=[],
    downloadUrl="https://github.com/trilex07/TrilexModInstaller/releases/download/installer-1.1.5/" + PKG,
    downloadBytes=0, archiveSha256="", expandedBytes=0, rightsVerified=True,
    rightsEvidence="Original Trilex proxy and panel art. OpenXR, MinHook and TXFG license texts included.",
    files=files, reason="")
(out / "module.json").write_text(json.dumps(module, indent=2) + "\n", encoding="utf-8")
print(len(files), "files,", len(arts), "vrui; t2 vrui", len(list((T2 / "vrui").glob("*.png"))))
