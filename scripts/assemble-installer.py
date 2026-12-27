"""Assemble the installer ZIP and its unsigned update manifest. This script never signs or publishes.

LIVE holds the assets of the current public release. The signed channel 10 catalog and the packages in the ZIP are read from LIVE as well.
Usage: assemble-installer.py LIVE TrilexModInstaller.exe FRESH_OUTPUT
"""
from pathlib import Path
import base64
import hashlib
import json
import re
import sys
import zipfile

VERSION = re.search(r"<Version>([\d.]+)</Version>", (Path(__file__).resolve().parents[1] / "Directory.Build.props").read_text(encoding="utf-8"))[1]
NAME = "TrilexModInstaller-win-x64.zip"
URL = f"https://github.com/trilex07/TrilexModInstaller/releases/download/installer-{VERSION}/{NAME}"
sha = lambda data: hashlib.sha256(data).hexdigest()


def build(live, exe, out):
    repo = Path(__file__).resolve().parents[1]
    envelope = (live / "catalog-c10.signed.json").read_bytes()
    if json.loads(envelope) != json.loads((repo / "catalog/bootstrap.json").read_bytes()):
        raise ValueError("The embedded catalog is not the live channel 10 catalog")
    catalog = json.loads(base64.b64decode(json.loads(envelope)["payload"], validate=True))
    core = {g["id"]: next(m for m in g["modules"] if m["id"] == "vr-core") for g in catalog["games"] if g["id"] in ("singularity", "martha", "crisol", "killingfloor3")}
    packages = {game: (live / module["downloadUrl"].rsplit("/", 1)[1]).read_bytes() for game, module in core.items()}
    for game, data in packages.items():
        if sha(data).upper() != core[game]["archiveSha256"].upper() or len(data) != core[game]["downloadBytes"]:
            raise ValueError(f"{game} package does not match catalog {catalog['version']}")
    files = {
        "LICENSE": (repo / "LICENSE").read_bytes(),
        "THIRD-PARTY-NOTICES.md": (repo / "THIRD-PARTY-NOTICES.md").read_bytes(),
        "TrilexModInstaller.exe": exe.read_bytes(),
        "catalog.signed.json": envelope,
        "packages/vr-core.zip": packages["singularity"],
        "packages/martha/vr-core.zip": packages["martha"],
        "packages/crisol/vr-core.zip": packages["crisol"],
        "packages/killingfloor3/vr-core.zip": packages["killingfloor3"],
    }
    files["SHA256SUMS.txt"] = "".join(f"{sha(data)}  {name}\n" for name, data in files.items()).encode()
    out.mkdir(parents=True)
    target = out / NAME
    with zipfile.ZipFile(target, "x") as archive:
        for name, data in files.items():
            archive.writestr(name, data, zipfile.ZIP_STORED if name.endswith((".exe", ".zip")) else zipfile.ZIP_DEFLATED)
    with zipfile.ZipFile(target) as archive:
        if archive.namelist() != list(files) or any(archive.read(n) != d for n, d in files.items()):
            raise ValueError("Bundle mismatch")
    data = target.read_bytes()
    manifest = dict(schemaVersion=1, version=VERSION, downloadUrl=URL, downloadBytes=len(data), sha256=sha(data).upper())
    (out / "update.unsigned.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
    print(catalog["version"], len(data), manifest["sha256"])


if __name__ == "__main__":
    build(*map(Path, sys.argv[1:4]))
