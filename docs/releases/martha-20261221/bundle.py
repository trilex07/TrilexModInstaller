"""Assemble the candidate for local testing. This script never publishes a release."""
from pathlib import Path
import base64
import hashlib
import json
import zipfile
from stage import ASSET, BASE, OUT, digest, read, write


def catalog(path):
    return json.loads(base64.b64decode(json.loads(path.read_bytes())["payload"]))


def build():
    release = OUT / "release"
    bundle = OUT / "bundle"
    old = catalog(OUT / "base/catalog-c4.signed.json")
    current = catalog(release / "catalog-c5.signed.json")
    if current["version"] != "1.1.153" or current["games"][:-1] != old["games"]:
        raise ValueError("An existing game changed")
    for path in (OUT / "base").glob("catalog*.signed.json"):
        read(release / path.name, digest(path.read_bytes()))
    read(bundle / "catalog.signed.json", digest((release / "catalog-c5.signed.json").read_bytes()))
    exe = "TrilexModInstaller.exe"
    read(bundle / exe, digest((OUT / "publish" / exe).read_bytes()))
    entries = ["LICENSE", "THIRD-PARTY-NOTICES.md", exe, "catalog.signed.json"]
    for game_id, name in (("singularity", "packages/vr-core.zip"), ("martha", "packages/martha/vr-core.zip")):
        game, = (g for g in current["games"] if g["id"] == game_id)
        core, = (m for m in game["modules"] if m["id"] == "vr-core")
        data = read(bundle / name, core["archiveSha256"])
        if len(data) != core["downloadBytes"] or (game_id == "martha" and data != (release / ASSET).read_bytes()):
            raise ValueError(name)
        entries.append(name)
    sums = "".join(f"{hashlib.sha256((bundle / name).read_bytes()).hexdigest()}  {name}\n" for name in entries)
    (bundle / "SHA256SUMS.txt").write_bytes(sums.encode())
    entries.append("SHA256SUMS.txt")
    target = release / "TrilexModInstaller-win-x64.zip"
    with zipfile.ZipFile(target, "x") as archive:
        for name in entries:
            archive.write(bundle / name, name, zipfile.ZIP_STORED if name.endswith((".exe", ".zip")) else zipfile.ZIP_DEFLATED)
    with zipfile.ZipFile(target) as archive:
        if archive.namelist() != entries or any(archive.read(k) != (bundle / k).read_bytes() for k in entries):
            raise ValueError("Bundle mismatch")
    manifest = dict(schemaVersion=1, version="1.1.15", downloadUrl=BASE + target.name,
                    downloadBytes=target.stat().st_size, sha256=digest(target.read_bytes()))
    write(OUT / "update.json", manifest)
    print(target.name, manifest["downloadBytes"], manifest["sha256"])


if __name__ == "__main__":
    build()
