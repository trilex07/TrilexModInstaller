"""Refresh the portable installer while retaining its verified signed game packages."""

import argparse
import base64
import hashlib
import json
from pathlib import Path
import zipfile


PREDECESSOR = "31556AAF0458CFB900493126549E1C44CFAD94B841EEE969883C89A3B07F1910"
CATALOG = "84382D28B07EF068B78D7318BE54038AEBD33928DEC0540FE8670393F7EF3A87"
EXECUTABLE = "TrilexModInstaller.exe"
ENVELOPE = "catalog.signed.json"
SUMS = "SHA256SUMS.txt"


def digest(data):
    return hashlib.sha256(data).hexdigest().upper()


def verify_package_paths(bundle, catalog):
    expected = {}
    required = set()
    for game in catalog["games"]:
        profiles = game.get("buildProfiles") or []
        variants = [profile["modules"] for profile in profiles] or [game["modules"]]
        root = "packages" if game["id"] == "singularity" else "packages/" + game["id"]
        for variant in variants:
            for module in variant:
                checksum = module.get("archiveSha256")
                if not checksum:
                    continue
                filename = checksum.upper() if profiles else module["id"]
                path = f"{root}/{filename}.zip"
                expected[path] = (checksum.upper(), module["downloadBytes"])
                if module["required"]:
                    required.add(path)
    bundled = {name for name in bundle.namelist() if name.startswith("packages/") and name.endswith(".zip")}
    if not required <= bundled or not bundled <= expected.keys():
        raise ValueError("Missing required or unexpected bundled game packages")
    for path in bundled:
        package = bundle.read(path)
        if (digest(package), len(package)) != expected[path]:
            raise ValueError(f"Package differs from the signed catalog: {path}")
    return len(bundled)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("predecessor", "exe", "notes", "output"):
        parser.add_argument(f"--{name}", type=Path, required=True)
    args = parser.parse_args()
    with args.predecessor.open("rb") as stream:
        if hashlib.file_digest(stream, "sha256").hexdigest().upper() != PREDECESSOR:
            raise ValueError("Unexpected predecessor bundle")
    launcher = args.exe.read_bytes()
    if b"GuidedWindow" not in launcher or b"ManualKit" not in launcher:
        raise ValueError("Expected guided single-file installer")
    changes = {EXECUTABLE: launcher}
    sums = {}
    with zipfile.ZipFile(args.predecessor) as source:
        envelope = source.read(ENVELOPE)
        if digest(envelope) != CATALOG:
            raise ValueError("Unexpected signed catalog")
        catalog = json.loads(base64.b64decode(json.loads(envelope)["payload"], validate=True))
        package_count = verify_package_paths(source, catalog)
        names = source.namelist()
        if len(names) != len({name.casefold() for name in names}):
            raise ValueError("Duplicate bundle entries")
        for name in ("README.md", "RELEASE-NOTES.md"):
            changes[name] = args.notes.read_bytes().rstrip() + b"\n\n" + source.read(name)
        with zipfile.ZipFile(args.output, "x") as target:
            for entry in source.infolist():
                name = entry.filename
                if name == SUMS:
                    continue
                data = changes[name] if name in changes else source.read(name)
                sums[name] = digest(data)
                target.writestr(entry, data)
            target.writestr(SUMS, "".join(f"{value}  {name}\n" for name, value in sorted(sums.items())))
    with zipfile.ZipFile(args.output) as target:
        if set(target.namelist()) != set(names):
            raise ValueError("Output bundle entries differ")
        for name, value in sums.items():
            if digest(target.read(name)) != value:
                raise ValueError(f"Output bundle verification failed: {name}")
    print(f"Verified catalog {catalog['version']}, {len(catalog['games'])} games and {package_count} package archives")


if __name__ == "__main__":
    main()
