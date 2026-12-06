"""Build unsigned canonical (1.1.51) and channel-2 (1.1.52) catalogs with updated rapture module."""
import base64
import copy
import json
from pathlib import Path

ROOT = Path(r"C:\Users\Trilex\vr-mods\installer-1.1.6b-20261205")
OUT = ROOT / "artifacts" / "rapture-20261206"
PUB_BEFORE = OUT / "public-before"


def update_catalog(signed_path: Path, expected_prev_ver: str, new_ver: str, packed: dict, out_path: Path) -> None:
    env = json.loads(signed_path.read_bytes())
    cat = json.loads(base64.b64decode(env["payload"]))
    assert cat["version"] == expected_prev_ver, f"expected {expected_prev_ver}, got {cat['version']}"
    orig = copy.deepcopy(cat)

    rapture_games = [g for g in cat["games"] if g["id"] == "rapture"]
    assert len(rapture_games) == 1
    g = rapture_games[0]
    assert [m["version"] for m in g["modules"]] == ["0.1.0-20261130"], g["modules"]
    g["modules"] = [packed]
    cat["version"] = new_ver

    # Audit: every other game and every non-module field of rapture must remain identical.
    assert [x for x in cat["games"] if x["id"] != "rapture"] == [x for x in orig["games"] if x["id"] != "rapture"]
    r_orig = [x for x in orig["games"] if x["id"] == "rapture"][0]
    assert {k: v for k, v in g.items() if k != "modules"} == {k: v for k, v in r_orig.items() if k != "modules"}

    out_path.write_text(json.dumps(cat, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"wrote {out_path.name}: version {expected_prev_ver} -> {new_ver}, rapture={g['modules'][0]['version']}")


def main() -> None:
    packed = json.loads((OUT / "rapture-vr-core-20261206.zip.module.json").read_bytes().decode("utf-8-sig"))
    update_catalog(PUB_BEFORE / "catalog.signed.json", "1.1.49", "1.1.51", packed, OUT / "catalog-1.1.51.unsigned.json")
    update_catalog(PUB_BEFORE / "catalog-c2.signed.json", "1.1.50", "1.1.52", packed, OUT / "catalog-c2-1.1.52.unsigned.json")


if __name__ == "__main__":
    main()
