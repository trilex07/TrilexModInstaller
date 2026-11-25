"""Refreshed installer 1.1.5 bundle for the Rapture preview 2026-11-25 (same procedure as bl3vr-desktop-mirror-1.1.5/refresh.py).

Base: the newest published bundle (Borderlands3-Left-Eye, catalog 1.1.20). Changes: catalog.signed.json -> published 1.1.24,
packages for every module whose archive differs between 1.1.20 and 1.1.24 (Rapture, Wonderlands Steam/Epic wheel),
README.md / RELEASE-NOTES.md get a note on top, SHA256SUMS.txt is rebuilt. Everything else is byte-identical.

    python scripts/assemble-rapture-bundle-20261125.py <base bundle zip>
"""
import base64, hashlib, json, sys, zipfile
from pathlib import Path

STAGE = Path(__file__).resolve().parents[1] / 'artifacts' / 'rapture-20261125'
ZIP = 'Trilex-Mod-Installer-1.1.5-Rapture-20261125-win-x64.zip'
SIGNED = 'catalog-1.1.24.signed.json'
SUMS = 'SHA256SUMS-Rapture-Bundle-20261125.txt'
NOTE = """## Everybody's Gone to the Rapture VR preview update (2026-11-25)

This update answers the feedback on the 2026-11-23 preview. It was checked in an OpenXR simulator only; none of it has
been through a physical headset yet, and the game stays a preview.

- Pause menu: both eyes show the same picture on the flat screen.
- Opening movie, intro cutscene and logo: shown complete on a 16:9 screen.
- Subtitles: more room for long lines on both sides.
- Graphics quality: the mod keeps your own graphics options. If the frame rate drops for more than 5 seconds it lowers
  them for that session only.
- Blur when turning the head at a fixed render size such as 140 %: when the graphics card cannot hold the full headset
  rate, the mod switches to an even pace with generated in-between frames (60 + 30 or 45 + 45 at 90 Hz).
- New in the VR panel: Colour boost (Off / Soft / Vivid, needs FXAA or TAA) and Standing / Seated (recentres at your
  current head height).

Select **Everybody's Gone to the Rapture VR** and install over the previous preview. Your VR panel settings and save are kept.
This bundle also includes the current Wonderlands (Steam and Epic) and Borderlands 3 (Steam and Epic) packages.
"""

def sha(data): return hashlib.sha256(data).hexdigest().upper()
def decode(data): return json.loads(base64.b64decode(json.loads(data)['payload']))
def modules(catalog):
    out = {}
    for g in catalog['games']:
        for m in g['modules']: out[(g['id'], None, m['id'])] = m
        for p in g.get('buildProfiles') or []:
            for m in p['modules']: out[(g['id'], p['id'], m['id'])] = m
    return out
def bundled(source, game, mod):
    """Path of this module's archive inside the bundle, by content hash."""
    names = [n for n in (f"packages/{game}/{mod['archiveSha256'].upper()}.zip", f"packages/{game}/{mod['id']}.zip") if n in source.namelist()]
    return next((n for n in names if sha(source.read(n)) == mod['archiveSha256'].upper()), None)

def main(base):
    signed = (STAGE / SIGNED).read_bytes(); new = modules(decode(signed))
    with zipfile.ZipFile(base) as source:
        old = modules(decode(source.read('catalog.signed.json')))
        assert set(old) == set(new), 'module set changed'
        changes = {'catalog.signed.json': signed}; remove = {'SHA256SUMS.txt'}
        for key, mod in new.items():
            game = key[0]
            if mod['archiveSha256'] == old[key]['archiveSha256']: continue
            if bundled(source, game, mod): continue            # default module list mirrors a profile already handled
            name = mod['downloadUrl'].rsplit('/', 1)[-1]
            blob = next(p for p in (STAGE / name, STAGE / 'public-before' / name) if p.exists()).read_bytes()
            assert sha(blob) == mod['archiveSha256'].upper() and len(blob) == mod['downloadBytes'], name
            prev = bundled(source, game, old[key])
            assert prev, ('old archive not in bundle', key)
            remove.add(prev)
            target = prev if prev.endswith('/' + mod['id'] + '.zip') else f"packages/{game}/{mod['archiveSha256'].upper()}.zip"
            changes[target] = blob
            print('replace', key, prev, '->', target, name)
        remove -= set(changes)
        for name in ('README.md', 'RELEASE-NOTES.md'):
            changes[name] = NOTE.encode() + b'\n---\n\n' + source.read(name)
        names = sorted(({n for n in source.namelist() if not n.endswith('/')} - remove) | set(changes))
        checks = {}
        with zipfile.ZipFile(STAGE / ZIP, 'x', zipfile.ZIP_DEFLATED, compresslevel=3) as output:
            for name in names:
                content = changes[name] if name in changes else source.read(name)
                checks[name] = sha(content); output.writestr(name, content)
            output.writestr('SHA256SUMS.txt', ''.join(f'{d}  {n}\n' for n, d in checks.items()))
        with zipfile.ZipFile(STAGE / ZIP) as output:
            assert output.testzip() is None and set(output.namelist()) == set(names) | {'SHA256SUMS.txt'}
            assert all(sha(output.read(n)) == d for n, d in checks.items())
            same = [n for n in names if n not in changes]
            assert all(sha(source.read(n)) == checks[n] for n in same)
            for key, mod in new.items():   # every module that the base bundle carried offline is still carried, at its new hash
                if bundled(source, key[0], old[key]): assert bundled(output, key[0], mod), ('missing in bundle', key)
            print('unchanged', len(same), 'changed/added', sorted(changes), 'removed', sorted(remove - set(changes)))
    (STAGE / SUMS).write_text(f'{sha((STAGE / ZIP).read_bytes())}  {ZIP}\n', encoding='ascii', newline='\n')
    print((STAGE / SUMS).read_text())

main(sys.argv[1])
