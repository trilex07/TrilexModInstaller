"""Stage the simulator-tested Darkness II core against signed catalog 1.1.37."""

import argparse
import base64
import copy
import json
from pathlib import Path
import runpy
import subprocess


BASE_SHA = "35BCE92FD80C69307B7CB45754660E82E1E9F1EF7ED626DD69E7CF1E4E912180"
DLL_SHA = "62D2B24216B10481530CE2A7DBE41615D77772650292AEC608CA616117BB6284"
ASSET = "darkness2-vr-core-20261203-tentacle.zip"
MODULE_VERSION = "1.1.5-20261203-darkness-tentacle"
BASE_VERSION, VERSION = "1.1.37", "1.1.38"
RELEASE = "https://github.com/trilex07/TrilexModInstaller/releases/download/installer-1.1.5"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("tool", "catalog", "core", "dll", "output"):
        parser.add_argument(f"--{name}", type=Path, required=True)
    args = parser.parse_args()

    path = Path(__file__).resolve()
    runtime = runpy.run_path(str(path.with_name("refresh-darkness-runtime.py")))
    signed_bytes = args.catalog.read_bytes()
    if runtime["sha"](signed_bytes) != BASE_SHA:
        raise ValueError("Unexpected canonical catalog bytes")
    key = path.parents[1] / "catalog/trusted-publisher.pem"
    subprocess.run([str(args.tool.resolve()), "verify", str(args.catalog), str(key)], check=True)
    envelope = json.loads(signed_bytes)
    original = json.loads(base64.b64decode(envelope["payload"], validate=True))
    if original["version"] != BASE_VERSION:
        raise ValueError("Unexpected canonical catalog version")

    updated, archive = runtime["refresh"](original, args.core.read_bytes(), args.dll.read_bytes(), DLL_SHA)
    game = next(game for game in updated["games"] if game["id"] == "darkness2")
    core = next(module for module in game["modules"] if module["id"] == "vr-core")
    core.update(version=MODULE_VERSION, downloadUrl=f"{RELEASE}/{ASSET}")
    updated["version"] = VERSION

    # Verify the full update scope before producing the unsigned catalog.
    restored = copy.deepcopy(updated)
    restored["version"] = BASE_VERSION
    old_game = next(game for game in original["games"] if game["id"] == "darkness2")
    restored_game = next(game for game in restored["games"] if game["id"] == "darkness2")
    index = next(i for i, module in enumerate(restored_game["modules"]) if module["id"] == "vr-core")
    restored_game["modules"][index] = old_game["modules"][index]
    if restored != original:
        raise ValueError("Catalog changed outside the Darkness II core and version")
    old_files = old_game["modules"][index]["files"]
    expected_files = copy.deepcopy(old_files)
    next(file for file in expected_files if file["path"] == "d3d9.dll")["sha256"] = DLL_SHA
    if core["files"] != expected_files:
        raise ValueError("Package changed outside d3d9.dll")

    args.output.mkdir(exist_ok=False)
    (args.output / ASSET).write_bytes(archive)
    (args.output / "catalog.unsigned.json").write_text(
        json.dumps(updated, ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
    )
    print(f"PASS scoped catalog {VERSION}, {len(archive)} bytes, SHA-256 {runtime['sha'](archive)}")


if __name__ == "__main__":
    main()
