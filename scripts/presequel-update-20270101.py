"""Build Pre-Sequel VR 0.1.11 on the signed catalogs of the live Latest release.

Usage: python scripts/presequel-update-20270101.py TOOLS PARENT PREVIOUS DLL DLL_SHA256 OUTPUT
PARENT holds the verified assets of the live release. PREVIOUS is the published 0.1.10 package.
Only channels 8 to 10 carry 0.1.10 with the licensed vest pair. The older channels stay frozen.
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
TAG = "presequel-0.1.11-20270101"
VERSION = "0.1.11-20270101"
ARCHIVE = "presequel-vr-core-20270101.zip"
PREVIOUS_VERSION = "0.1.10-20261227"
PROXY = "d3d9.dll"
CHANNELS = {"catalog-c8": ("1.1.233", "1.1.236"), "catalog-c9": ("1.1.234", "1.1.237"), "catalog-c10": ("1.1.235", "1.1.238")}
sha = lambda b: hashlib.sha256(b).hexdigest().upper()


def machine(data):
    offset = int.from_bytes(data[60:64], "little")
    return data[offset + 4:offset + 6]


def pack(old):
    assert old["version"] == PREVIOUS_VERSION and old["archiveSha256"].upper() == sha(previous.read_bytes())
    dll = dll_path.read_bytes()
    assert sha(dll) == sys.argv[5].upper() and dll[:2] == b"MZ" and machine(dll) == b"\x4c\x01"
    # Features of 0.1.10 that the update must keep, then the marker of this fix.
    for text in ("TrilexVest\\bhaptics_library.dll", "event=txrfg_initialized", "event=sim_directory_refused"):
        assert text.encode() in dll or text.encode("utf-16le") in dll, text
    m = copy.deepcopy(old)
    refs = {f["entry"]: f for f in m["files"] if f["kind"] == "copy"}
    entry, = [k for k in refs if k.split("/")[-1] == PROXY]
    refs[entry]["sha256"] = sha(dll)
    dest = out / ARCHIVE
    with zipfile.ZipFile(previous) as src, zipfile.ZipFile(dest, "x", zipfile.ZIP_DEFLATED) as z:
        assert sorted(refs) == sorted(src.namelist())
        for n in src.namelist():
            data = dll if n == entry else src.read(n)
            assert sha(data) == refs[n]["sha256"].upper()
            z.writestr(zipfile.ZipInfo(n, (2026, 1, 1, 0, 0, 0)), data, compress_type=zipfile.ZIP_DEFLATED)
        m["expandedBytes"] = sum(i.file_size for i in z.infolist())
    with zipfile.ZipFile(previous) as src, zipfile.ZipFile(dest) as z:
        assert {k for k in src.namelist() if z.read(k) != src.read(k)} == {entry}
    m.update(version=VERSION, downloadBytes=dest.stat().st_size, archiveSha256=sha(dest.read_bytes()),
             downloadUrl=f"https://github.com/trilex07/TrilexModInstaller/releases/download/{TAG}/{ARCHIVE}")
    return m


out.mkdir(parents=True)
old = new = None
for name, (was, now) in CHANNELS.items():
    path = parent / (name + ".signed.json")
    subprocess.run([tools, "verify", path, "catalog/trusted-publisher.pem"], check=True)
    cat = json.loads(base64.b64decode(json.loads(path.read_bytes())["payload"], validate=True))
    assert cat["version"] == was
    game, = [g for g in cat["games"] if g["id"] == "presequel"]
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
for label, module in (("old", old), ("new", new)):
    (out / (label + ".json")).write_text(json.dumps(module, ensure_ascii=False), encoding="utf-8")
