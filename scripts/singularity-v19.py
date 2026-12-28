"""Build Singularity VR v19-20261228 on the signed catalogs of the live Latest release.

Usage: python scripts/singularity-20261228.py TOOLS PARENT PREVIOUS DLL DLL_SHA256 OUTPUT
PARENT holds the verified assets of the live release. PREVIOUS is the published 1.1.24 package.
Only channels 8 to 10 serve clients that accept the licensed vest pair. The older channels stay frozen.
Sign the three output catalogs separately with Installer.Tools.
"""
import base64
import copy
import hashlib
import json
from pathlib import Path
import subprocess
import sys
import zipfile

if not __debug__:
    raise RuntimeError("Run with verification enabled")
tools, parent, previous, dll_path = map(Path, sys.argv[1:5])
out = Path(sys.argv[6])
TAG = "installer-1.1.25"
VERSION = "v19-20261228"
ARCHIVE = "singularity-vr-core-v19-20261228.zip"
PREVIOUS = "3BD1D671788C49076C2C50E61DE3C94E3E7C1F538393D0DBF9623EC53277D824"
PROXY = "Binaries/d3d9.dll"
CHANNELS = {"catalog-c8": ("1.1.219", "1.1.224"), "catalog-c9": ("1.1.220", "1.1.225"), "catalog-c10": ("1.1.223", "1.1.226")}
sha = lambda b: hashlib.sha256(b).hexdigest().upper()


def pack(old):
    assert old["version"] == "v18-20261228" and old["archiveSha256"].upper() == PREVIOUS == sha(previous.read_bytes())
    dll = dll_path.read_bytes()
    assert sha(dll) == sys.argv[5].upper() and dll[:2] == b"MZ"
    # Every feature a former public build had, then the new ones.
    for text in (b"bhaptics_library", b"LaserSightStyle", b"LeftHanded", b"RecenterChord",
                 b"TrackedSupportAim", b"TmdHolsterWrist", b"TmdValkyrieAttachmentOwnerFix"):
        assert text in dll or text.decode().encode("utf-16le") in dll, text
    m = copy.deepcopy(old)
    refs = {f["entry"]: f for f in m["files"] if f["kind"] == "copy"}
    refs[PROXY]["sha256"] = sha(dll)
    dest = out / ARCHIVE
    with zipfile.ZipFile(previous) as src, zipfile.ZipFile(dest, "x", zipfile.ZIP_DEFLATED) as z:
        assert sorted(refs) == sorted(src.namelist())
        for n in src.namelist():
            data = dll if n == PROXY else src.read(n)
            assert sha(data) == refs[n]["sha256"].upper()
            z.writestr(zipfile.ZipInfo(n, (2026, 1, 1, 0, 0, 0)), data, compress_type=zipfile.ZIP_DEFLATED)
        m["expandedBytes"] = sum(i.file_size for i in z.infolist())
    m.update(version=VERSION, downloadBytes=dest.stat().st_size, archiveSha256=sha(dest.read_bytes()),
             downloadUrl=f"https://github.com/trilex07/TrilexModInstaller/releases/download/{TAG}/{ARCHIVE}")
    return m


out.mkdir(parents=True)
old = new = None
for name, (was, now) in CHANNELS.items():
    path = parent / ("catalog-1.1.223.signed.json" if name == "catalog-c10" else name + ".signed.json")
    subprocess.run([tools, "verify", path, "catalog/trusted-publisher.pem"], check=True)
    cat = json.loads(base64.b64decode(json.loads(path.read_bytes())["payload"], validate=True))
    assert cat["version"] == was
    game, = [g for g in cat["games"] if g["id"] == "singularity"]
    assert not game.get("buildProfiles") and game["modules"][0]["id"] == "vr-core"
    if new is None:
        old, new = game["modules"][0], pack(game["modules"][0])
    assert game["modules"][0] == old
    game["modules"][0] = new
    cat["version"] = now
    with (out / (name + ".json")).open("x", encoding="utf-8", newline="\n") as f:
        json.dump(cat, f, ensure_ascii=False, indent=2)
        f.write("\n")
print(ARCHIVE, new["archiveSha256"], new["downloadBytes"])
