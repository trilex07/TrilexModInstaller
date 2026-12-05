# Stage the Steam or Epic BL3VR module 2026.12.05b (catalog 1.1.43): R3 wheels, shoulder zone, no DLSS bundle yet.
import hashlib, json, shutil, sys
from pathlib import Path
store = sys.argv[1]; R = Path(__file__).parent
BIN = "OakGame/Binaries/Win64/"
MOD = Path("C:/Users/Trilex/bl3vr-integration-20261204")
SDK = Path("C:/Users/Trilex/Tiny Tina VR/tools-local/dlss-sdk")
cfg = {"steam": dict(dll=MOD/"build/r_int_vis/Release/xinput1_3.dll", pre="0689140A81DCD0F4", before="1a6c9bdd1a7b8b56b11e8a315b9549886e647e7b4ff508ad056f1d3f5f704e05",
                     base=R/"dl/s/runtime", readme=R/"readme-steam.txt", pkg="borderlands3-vr-steam-20261205b.zip", ver="2026.12.05b-steam",
                     label={"en": "Borderlands 3 VR (Steam)", "pl": "Borderlands 3 VR (Steam)"}),
       "epic": dict(dll=MOD/"build/r_int_epic/Release/xinput1_3.dll", pre="E97C5B549892867E", before="666aaea137fab4b1ec9f86d8cc28c438ed7cba9d27334bcadef405447c0e64b8",
                    base=R/"dl/e/runtime", readme=R/"readme-epic.txt", pkg="borderlands3-vr-epic-20261205b.zip", ver="2026.12.05b-epic-preview",
                    label={"en": "Borderlands 3 VR (Epic preview)", "pl": "Borderlands 3 VR (Epic, wersja testowa)"})}[store]
dll = cfg["dll"].read_bytes(); assert hashlib.sha256(dll).hexdigest().upper().startswith(cfg["pre"])
ngx = (SDK/"lib/Windows_x86_64/rel/nvngx_dlss.dll").read_bytes(); assert hashlib.sha256(ngx).hexdigest().startswith("d00b5b0ab29c3ca1")
out = R/store; stage = out/"stage"
if stage.exists(): shutil.rmtree(stage)
files = []
def add(rel, data, own, before=None):
    entry = "runtime/" + rel; t = stage/entry
    t.parent.mkdir(parents=True, exist_ok=True); t.write_bytes(data)
    row = dict(path=BIN + rel, entry=entry, sha256=hashlib.sha256(data).hexdigest(), kind="copy", ownership=own)
    if before: row["beforeSha256"] = before
    files.append(row)
add("xinput1_3.dll", dll, "mod-authored", cfg["before"])
for n in ("openxr_loader.dll", "LICENSE-OpenXR.txt", "LICENSE-MinHook.txt", "LICENSE-TXFG.txt"):
    add("BL3VR/" + n, (cfg["base"]/"BL3VR"/n).read_bytes(), "licensed")
# DLSS is NOT bundled: installer 1.1.5 only accepts its fixed BL3 target list (Paths.Borderlands3Target).
add("BL3VR/README-Borderlands3VR.txt", cfg["readme"].read_bytes(), "mod-authored")
arts = sorted((cfg["base"]/"vrui").glob("*.png"))
for a in arts: add("vrui/" + a.name, a.read_bytes(), "mod-authored")
vals = json.load(open(R/"inivalues.json"))
files.append(dict(path=BIN + "Borderlands3VR.ini", entry="", sha256="", kind="ini", ownership="mod-authored", iniValues=vals))
module = dict(id="vr-core", labels=cfg["label"], version=cfg["ver"], state="stable", required=True, dependencies=[],
    downloadUrl="https://github.com/trilex07/TrilexModInstaller/releases/download/installer-1.1.5/" + cfg["pkg"],
    downloadBytes=0, archiveSha256="", expandedBytes=0, rightsVerified=True,
    rightsEvidence="Original Trilex proxy and panel art. OpenXR, MinHook and TXFG license texts included.",
    files=files, reason="")
(out/"module.json").write_text(json.dumps(module, indent=2) + "\n", encoding="utf-8")
print(store, len(files), "files,", len(arts), "vrui")
