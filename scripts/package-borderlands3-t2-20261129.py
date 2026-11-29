"""Release Borderlands 3 VR update T2 (Steam + Epic) on installer 1.1.5 as catalog 1.1.35.

stage    : rebuild both BL3 vr-core packages from the published 2026-11-27 cores, replacing only
           runtime/xinput1_3.dll and the INI values (owner headset-tested T2 profile), then write
           catalog.unsigned.json (1.1.35) from the verified signed 1.1.34 catalog.
assemble : rebuild the portable bundle from the live canonical bundle with the new signed
           catalog and BL3 packages; README / RELEASE-NOTES get the T2 notice; SHA256SUMS redone.
"""
import argparse
import base64
import configparser
import copy
import hashlib
import json
from pathlib import Path
import subprocess
import zipfile

ROOT = Path(__file__).resolve().parents[1]
BASE_CATALOG_VERSION = "1.1.34"
CATALOG_VERSION = "1.1.35"
BASE_CATALOG_SHA = "FAF063F03385964841CCA3D2D57C6244B3FF587BB418E115D3109E013B5CC74A"
BASE_BUNDLE_SHA = "C5CD77B88894401F6E040E5CF95911CA27213CB72C1D319C6B83CE92743FBDB5"
RELEASE = "https://github.com/trilex07/TrilexModInstaller/releases/download/installer-1.1.5/"
STORES = {
    "steam": dict(old="borderlands3-vr-steam-hsfg-auto-20261127.zip",
                  old_sha="3672181914265DA29A4CA278D64D4A5B0894EEBE066ABB179C8D29548F3EBB5F",
                  dll_sha="13B944DD4A55B58B810AA4AD02DFAA332A3A1BFFA3224FBE78BFD10724215672",
                  asset="borderlands3-vr-steam-t2-20261129.zip", version="2026.11.29-steam-t2"),
    "epic": dict(old="borderlands3-vr-epic-hsfg-auto-20261127.zip",
                 old_sha="CCC4DA78699E92A9DBF21BD3234AFC9D6387288EBE7B9C4C92437B579C70C225",
                 dll_sha=None,  # pinned on the command line (--epic-sha) from the BL3VR build
                 asset="borderlands3-vr-epic-t2-20261129.zip", version="2026.11.29-epic-t2"),
}
DLL_ENTRY = "runtime/xinput1_3.dll"
INI_PATH = "OakGame/Binaries/Win64/Borderlands3VR.ini"


def sha(data):
    return hashlib.sha256(data).hexdigest().upper()


def payload(path):
    return json.loads(base64.b64decode(json.loads(Path(path).read_bytes())["payload"], validate=True))


def verify(tools, path):
    subprocess.run([str(Path(tools).resolve()), "verify", str(path), str(ROOT / "catalog/trusted-publisher.pem")], check=True)


def bl3_module(catalog, store):
    game = next(g for g in catalog["games"] if g["id"] == "borderlands3")
    profile = next(p for p in game["buildProfiles"] if p["id"] == store)
    return next(m for m in profile["modules"] if m["id"] == "vr-core")


def ini_values(profile):
    cfg = configparser.ConfigParser(interpolation=None, strict=False)
    cfg.optionxform = str
    cfg.read(profile, encoding="utf-8-sig")
    values = {f"Experimental/{k}": v for k, v in cfg["Experimental"].items()}
    if not values or any(k.startswith("OpenXR/") for k in values):
        raise ValueError("Unexpected profile")
    return values


def stage(args):
    base = Path(args.catalog).read_bytes()
    if sha(base) != BASE_CATALOG_SHA:
        raise ValueError("Unexpected source catalog bytes")
    verify(args.tools, args.catalog)
    catalog = payload(args.catalog)
    if catalog["version"] != BASE_CATALOG_VERSION:
        raise ValueError("Unexpected source catalog version")
    values = ini_values(args.profile)
    out = Path(args.output).resolve()
    out.mkdir(parents=True, exist_ok=False)
    dlls = {"steam": Path(args.steam_dll).read_bytes(), "epic": Path(args.epic_dll).read_bytes()}
    pins = {"steam": STORES["steam"]["dll_sha"], "epic": args.epic_sha.upper()}
    for store, spec in STORES.items():
        if sha(dlls[store]) != pins[store]:
            raise ValueError(f"{store} DLL is not the pinned build")
        old_zip = Path(args.cores) / spec["old"]
        if sha(old_zip.read_bytes()) != spec["old_sha"]:
            raise ValueError(f"Unexpected published {store} core")
        module = copy.deepcopy(bl3_module(catalog, store))
        if module["archiveSha256"].upper() != spec["old_sha"]:
            raise ValueError(f"Catalog {store} core differs from the published archive")
        root = out / f"stage-{store}"
        with zipfile.ZipFile(old_zip) as z:
            names = z.namelist()
            if DLL_ENTRY not in names:
                raise ValueError("Old core has no proxy DLL")
            for name in names:
                target = root / name
                target.parent.mkdir(parents=True, exist_ok=True)
                target.write_bytes(dlls[store] if name == DLL_ENTRY else z.read(name))
        replaced = ini = 0
        for row in module["files"]:
            if row["kind"] == "copy" and row["entry"] == DLL_ENTRY:
                row["sha256"] = sha(dlls[store]); replaced += 1
            elif row["kind"] == "ini" and row["path"] == INI_PATH:
                row["iniValues"] = values; ini += 1
        if replaced != 1 or ini != 1:
            raise ValueError("Unexpected module layout")
        module.update(version=spec["version"], downloadUrl=RELEASE + spec["asset"],
                      downloadBytes=0, archiveSha256="", expandedBytes=0)
        (out / f"module-{store}.json").write_text(json.dumps(module, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        subprocess.run([str(Path(args.tools).resolve()), "pack", str(out / f"module-{store}.json"), str(root),
                        str(out / spec["asset"])], check=True)
        packed = json.loads((out / (spec["asset"] + ".module.json")).read_bytes())
        target = bl3_module(catalog, store)
        target.clear(); target.update(packed)
    # The game-level module is the Steam default for clients without build-profile routing.
    game = next(g for g in catalog["games"] if g["id"] == "borderlands3")
    if [m["id"] for m in game["modules"]] != ["vr-core"]:
        raise ValueError("Unexpected game-level modules")
    game["modules"] = [copy.deepcopy(bl3_module(catalog, "steam"))]
    catalog["version"] = CATALOG_VERSION
    (out / "catalog.unsigned.json").write_text(json.dumps(catalog, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def assemble(args):
    with open(args.base, "rb") as f:
        if sha(f.read()) != BASE_BUNDLE_SHA:
            raise ValueError("Unexpected source bundle bytes")
    verify(args.tools, args.catalog)
    catalog = payload(args.catalog)
    if catalog["version"] != CATALOG_VERSION:
        raise ValueError("Unexpected replacement catalog version")
    old_catalog = payload(args.base_catalog)
    staged = Path(args.staged)
    adds, drops = {}, set()
    for store, spec in STORES.items():
        new = bl3_module(catalog, store)
        data = (staged / spec["asset"]).read_bytes()
        if sha(data) != new["archiveSha256"].upper() or len(data) != new["downloadBytes"]:
            raise ValueError(f"{store} package differs from the signed catalog")
        drops.add(f"packages/borderlands3/{bl3_module(old_catalog, store)['archiveSha256'].upper()}.zip")
        adds[f"packages/borderlands3/{new['archiveSha256'].upper()}.zip"] = data
    notes_name = "docs/BORDERLANDS3-T2-20261129.md"
    notes = Path(args.notes).read_bytes()
    adds[notes_name] = notes
    catalog_bytes = Path(args.catalog).read_bytes()
    notice = notes + b"\n\n---\n\n"
    sums = {}
    with zipfile.ZipFile(args.base) as old, zipfile.ZipFile(args.output, "x", zipfile.ZIP_DEFLATED) as out:
        names = old.namelist()
        if len(names) != len(set(names)) or not drops <= set(names) or "catalog.signed.json" not in names:
            raise ValueError("Unexpected source bundle entries")
        for info in old.infolist():
            name = info.filename
            if name in drops or name == "SHA256SUMS.txt":
                continue
            data = old.read(name)
            if name == "catalog.signed.json":
                data = catalog_bytes
            elif name in ("README.md", "RELEASE-NOTES.md"):
                data = notice + data
            sums[name] = sha(data).lower()
            out.writestr(info, data)
        for name, data in adds.items():
            sums[name] = sha(data).lower()
            out.writestr(name, data)
        manifest = "".join(f"{d}  {n}\n" for n, d in sorted(sums.items()))
        out.writestr("SHA256SUMS.txt", manifest)
    with zipfile.ZipFile(args.output) as z:
        if z.testzip() is not None:
            raise ValueError("Corrupt output bundle")
        for name, digest in sums.items():
            if sha(z.read(name)).lower() != digest:
                raise ValueError("Output checksum mismatch: " + name)
    print("bundle", sha(Path(args.output).read_bytes()))


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("step", choices=("stage", "assemble"))
    for name in ("tools", "catalog", "output", "steam-dll", "epic-dll", "epic-sha", "profile", "cores",
                 "base", "base-catalog", "staged", "notes"):
        p.add_argument("--" + name)
    a = p.parse_args()
    (stage if a.step == "stage" else assemble)(a)


if __name__ == "__main__":
    main()
