"""Stage the 2026-12-07 Wonderlands VR Steam module: the published 2026-11-25 package with the new runtime DLL and profile keys."""
import base64, copy, hashlib, json, shutil, zipfile
from pathlib import Path

ROOT = Path(r"C:\Users\Trilex\vr-mods\installer-1.1.6b-20261205")
OUT = ROOT / "artifacts" / "wonderlands-20261207"
STAGE = OUT / "stage"
PREV_ZIP = OUT / "public-before" / "wonderlands-vr-steam-wheel-20261125.zip"
PREV_SHA = "DF6F63527502C3E958D601F7BBD13B4B940E184F66FDF348EEBAD32E815B39E2"
DLL = Path(r"D:\projekty\wonderlands-dlaa-presenter-1205\build\Release\xinput1_3.dll")
DLL_SHA = "A37047089793D6358099ACC73C296C0CD25A0DEA783250CF60CCF94FF505C422"   # commit ded6cf3, headset-tested by the owner
TAG = "20261207"
RELEASE = "installer-1.1.6"
PACKAGE = f"wonderlands-vr-steam-fg-{TAG}.zip"
INI = {   # the owner's headset-tested frame generation / DLAA profile
    "Performance/DLSSMode": "6",
    "Stereo/ResolutionScale": "0.900",
    "Optimization/Profile": "3",
    "FrameGeneration/Auto": "1",
    "FrameGeneration/AutoBackend": "2",
    "FrameGeneration/AutoAdaptiveMult": "0",
    "FrameGeneration/AutoCrossGpu": "1",
    "FrameGeneration/AutoNeuralRepair": "1",
    "FrameGeneration/AutoGpuBudgetMs": "0.0",
    "FrameGeneration/TargetFPS": "90",
    "FrameGeneration/AutoFixedHold": "2",
    "FrameGeneration/AutoFixedHoldInterp": "1",
    "FrameGeneration/AutoFixedHoldMaxHeadDps": "80",
    "Experimental/OwnDevice12": "1",
    "Experimental/PresenterB12": "0",
}

def sha(p): return hashlib.sha256(Path(p).read_bytes()).hexdigest().upper()

def main():
    assert sha(PREV_ZIP) == PREV_SHA
    assert sha(DLL) == DLL_SHA, sha(DLL)
    raw = DLL.read_bytes().upper()
    assert b"VCRUNTIME140" not in raw and b"MSVCP140" not in raw, "xinput1_3.dll must use the static CRT"
    env = json.loads((OUT / "public-before" / "catalog.signed.json").read_bytes())
    cat = json.loads(base64.b64decode(env["payload"]))
    game = [g for g in cat["games"] if g["id"] == "wonderlands"][0]
    steam = [p for p in game["buildProfiles"] if p["id"] == "steam"][0]
    assert len(steam["modules"]) == 1 and game["modules"] == steam["modules"], "top-level module must be the Steam one"
    prev = steam["modules"][0]
    assert prev["version"] == "1.1.5-20261125" and prev["archiveSha256"] == PREV_SHA
    if STAGE.exists(): shutil.rmtree(STAGE)
    with zipfile.ZipFile(PREV_ZIP) as z: z.extractall(STAGE)
    module = copy.deepcopy(prev)
    for f in module["files"]:
        if f["kind"] == "copy": assert sha(STAGE / f["entry"]) == f["sha256"].upper(), f["entry"]
    shutil.copyfile(DLL, STAGE / "runtime" / "xinput1_3.dll")
    changed = 0
    for f in module["files"]:
        if f["entry"] == "runtime/xinput1_3.dll": f["sha256"] = DLL_SHA; changed += 1
        if f["kind"] == "ini":
            before = dict(f["iniValues"])
            f["iniValues"].update(INI)
            print("ini keys", len(before), "->", len(f["iniValues"]), "changed:", {k: (before.get(k), v) for k, v in INI.items() if before.get(k) != v})
            changed += 1
    assert changed == 2
    listed = {f["entry"] for f in module["files"] if f["entry"]}
    onDisk = {p.relative_to(STAGE).as_posix() for p in STAGE.rglob("*") if p.is_file()}
    assert listed == onDisk, (listed ^ onDisk)
    module["version"] = f"1.1.6-{TAG}"
    module["downloadUrl"] = f"https://github.com/trilex07/TrilexModInstaller/releases/download/{RELEASE}/{PACKAGE}"
    module["downloadBytes"] = 0; module["archiveSha256"] = ""; module["expandedBytes"] = 0
    (OUT / "module.json").write_text(json.dumps(module, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print("staged", PACKAGE, len(module["files"]), "files")

if __name__ == "__main__": main()
