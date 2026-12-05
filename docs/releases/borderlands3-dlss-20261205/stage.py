# BL3VR 2026.12.05c-dlss (catalog channel 2, installer 1.1.6+): the 2026.12.05b runtime byte for byte + bundled NVIDIA DLSS.
import hashlib, json, shutil, sys
from pathlib import Path
store = sys.argv[1]; R = Path(__file__).parent
BIN = "OakGame/Binaries/Win64/"
SDK = Path("C:/Users/Trilex/Tiny Tina VR/tools-local/dlss-sdk")
src = R / "dl" / {"steam": "s", "epic": "e"}[store] / "runtime"
cfg = {"steam": dict(pre="0689140A81DCD0F4", before="1a6c9bdd1a7b8b56b11e8a315b9549886e647e7b4ff508ad056f1d3f5f704e05",
                     pkg="borderlands3-vr-steam-20261205c.zip", ver="2026.12.05c-dlss-steam",
                     label={"en": "Borderlands 3 VR (Steam)", "pl": "Borderlands 3 VR (Steam)"}),
       "epic": dict(pre="E97C5B549892867E", before="666aaea137fab4b1ec9f86d8cc28c438ed7cba9d27334bcadef405447c0e64b8",
                    pkg="borderlands3-vr-epic-20261205c.zip", ver="2026.12.05c-dlss-epic-preview",
                    label={"en": "Borderlands 3 VR (Epic preview)", "pl": "Borderlands 3 VR (Epic, wersja testowa)"})}[store]
dll = (src / "xinput1_3.dll").read_bytes(); assert hashlib.sha256(dll).hexdigest().upper().startswith(cfg["pre"])
ngx = (SDK / "lib/Windows_x86_64/rel/nvngx_dlss.dll").read_bytes(); assert hashlib.sha256(ngx).hexdigest().startswith("d00b5b0ab29c3ca1")
dlss_note = ("\nDLSS / DLAA: this package includes NVIDIA DLSS (BL3VR/nvngx_dlss.dll), used on\n"
             "NVIDIA RTX GPUs; other GPUs fall back automatically. NVIDIA, GeForce RTX and DLSS\n"
             "are trademarks of NVIDIA Corporation. Contains the NVIDIA DLSS SDK runtime; see\n"
             "LICENSE-NVIDIA-RTX-SDK.txt.\n")
readme = (src / "BL3VR/README-Borderlands3VR.txt").read_text(encoding="utf-8").rstrip("\n") + "\n" + dlss_note
out = R / store; stage = out / "stage"
if stage.exists(): shutil.rmtree(stage)
files = []
def add(rel, data, own, before=None):
    entry = "runtime/" + rel; t = stage / entry
    t.parent.mkdir(parents=True, exist_ok=True); t.write_bytes(data)
    row = dict(path=BIN + rel, entry=entry, sha256=hashlib.sha256(data).hexdigest(), kind="copy", ownership=own)
    if before: row["beforeSha256"] = before
    files.append(row)
add("xinput1_3.dll", dll, "mod-authored", cfg["before"])
for n in ("openxr_loader.dll", "LICENSE-OpenXR.txt", "LICENSE-MinHook.txt", "LICENSE-TXFG.txt"):
    add("BL3VR/" + n, (src / "BL3VR" / n).read_bytes(), "licensed")
add("BL3VR/nvngx_dlss.dll", ngx, "licensed")
add("BL3VR/LICENSE-NVIDIA-RTX-SDK.txt", (SDK / "LICENSE.txt").read_bytes(), "licensed")
add("BL3VR/README-Borderlands3VR.txt", readme.encode("utf-8"), "mod-authored")
arts = sorted((src / "vrui").glob("*.png"))
for a in arts: add("vrui/" + a.name, a.read_bytes(), "mod-authored")
vals = json.load(open(R / "inivalues.json"))
files.append(dict(path=BIN + "Borderlands3VR.ini", entry="", sha256="", kind="ini", ownership="mod-authored", iniValues=vals))
module = dict(id="vr-core", labels=cfg["label"], version=cfg["ver"], state="stable", required=True, dependencies=[],
    downloadUrl="https://github.com/trilex07/TrilexModInstaller/releases/download/installer-1.1.6/" + cfg["pkg"],
    downloadBytes=0, archiveSha256="", expandedBytes=0, rightsVerified=True,
    rightsEvidence="Original Trilex proxy and panel art. OpenXR, MinHook and TXFG license texts included. NVIDIA DLSS runtime redistributed as part of the mod under the NVIDIA RTX SDKs license section 1(c); license text and NVIDIA attribution included.",
    files=files, reason="")
(out / "module.json").write_text(json.dumps(module, indent=2) + "\n", encoding="utf-8")
print(store, len(files), "files")
