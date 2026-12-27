"""Package the integrated bHaptics runtimes. Run from the installer checkout.

Usage: python scripts/native-20261227.py PREVIOUS OUTPUT TOOLS DLL_MANIFEST RELEASE_TAG SDK_DIR
PREVIOUS contains verified public release files. DLL_MANIFEST maps each channel
to its tested binary path and SHA-256. Signing is a separate step.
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
base, out, tools, manifest = map(Path, sys.argv[1:5])
tag = sys.argv[5]
sdk = Path(sys.argv[6])
dlls = json.loads(manifest.read_bytes())
games = {
    "singularity": ("Singularity", "v17-20261227", "d3d9.dll"),
    "darkness2": ("Darkness2", "1.1.9-20261227", "d3d9.dll"),
    "wonderlands": ("Wonderlands", "1.1.11-20261227", "xinput1_3.dll"),
    "rapture": ("Rapture", "0.1.2-20261227", "dinput8.dll"),
    "borderlands3": ("BL3", "2026.12.27", "xinput1_3.dll"),
    "trepang2": ("Trepang2", "0.2.4-20261227", "xinput1_3.dll"),
    "presequel": ("TPS", "0.1.10-20261227", "d3d9.dll"),
    "martha": ("Martha", "0.1.4-20261227", "xinput1_3.dll"),
    "crisol": ("Crisol", "0.9.2-20261227", "version.dll"),
}
def sha(data):
    return hashlib.sha256(data).hexdigest().upper()

def save(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open('x',encoding='utf-8',newline='\n') as f:
        json.dump(data,f,ensure_ascii=False,indent=2)
        f.write('\n')

cache = {}
def package(game, old):
    channel, version, proxy = games[game]
    name = old['downloadUrl'].split('/')[-1]
    if name in cache:
        before, after = cache[name]
        assert before == old
        return after
    assert old['id']=='vr-core' and name.endswith('.zip')
    key = channel
    if game in ('borderlands3','wonderlands'):
        key += '-epic' if '-epic-' in name else '-steam'
    if game=='borderlands3':
        version = old['version'].replace('2026.12.26b-',version+'-')
    assert version != old['version']
    dll_path, digest = dlls[key]
    dll = Path(dll_path).read_bytes()
    assert sha(dll)==digest.upper()
    assert b'registryAndInit' in dll and b'playDot' in dll
    assert 'TrilexVest\\bhaptics_library.dll'.encode('utf-16le') in dll
    assert 'Local\\Trilex.Vest'.encode('utf-16le') not in dll
    prev = base/name
    assert sha(prev.read_bytes())==old['archiveSha256'].upper()
    newname=name.rsplit('-2026',1)[0]+'-20261227-native'+('-nodlss' if '-nodlss' in name else '')+'.zip'
    assert newname not in {v['downloadUrl'].split('/')[-1] for _,v in cache.values()}
    m=copy.deepcopy(old)
    refs={f['entry']:f for f in m['files'] if f['kind']=='copy'}
    entry,=[k for k in refs if k.split('/')[-1]==proxy]
    dest=out/'packages'/newname
    dest.parent.mkdir(parents=True,exist_ok=True)
    with zipfile.ZipFile(prev) as src,zipfile.ZipFile(dest,'x',compression=zipfile.ZIP_DEFLATED) as z:
        assert sorted(refs)==sorted(src.namelist())
        for n in src.namelist():
            data=src.read(n)
            assert sha(data)==refs[n]['sha256'].upper()
            if game=='crisol' and n.endswith('/install-manifest.json'):
                config=json.loads(data)
                config['version']=version
                config['proxy']['sha256']=sha(dll).lower()
                data=(json.dumps(config,indent=2)+'\n').encode()
                refs[n]['sha256']=sha(data)
            if n==entry:
                machine=lambda b:b[int.from_bytes(b[60:64],'little')+4:int.from_bytes(b[60:64],'little')+6]
                assert dll[:2]==b'MZ' and machine(dll)==machine(data)
                data=dll
                refs[n]['sha256']=sha(data)
            z.writestr(zipfile.ZipInfo(n,(2026,1,1,0,0,0)),data,compress_type=zipfile.ZIP_DEFLATED)
        arch='x86' if machine(dll)==b'\x4c\x01' else 'x64'
        runtime=(sdk/'lib'/arch/'bhaptics_library.dll').read_bytes()
        assert machine(runtime)==machine(dll)
        notices=(sdk/'THIRD_PARTY_NOTICES.txt').read_bytes()
        notice=b"bHaptics SDK 2.7.1 - Copyright bHaptics Inc. All rights reserved.\r\nhttps://github.com/bhaptics/tact-cpp2/releases/tag/v2.7.1\r\nhttps://www.bhaptics.com/docs/legals/developer-license/en.pdf\r\n\r\n"
        for leaf,payload in [('bhaptics_library.dll',runtime),('THIRD_PARTY_NOTICES.txt',notice+notices)]:
            extra=copy.deepcopy(refs[entry])
            for k in ('entry','path'):
                extra[k]=extra[k][:-len(proxy)]+'TrilexVest/'+leaf
            extra.pop('beforeSha256',None)
            extra.update(ownership='licensed',sha256=sha(payload))
            assert extra['entry'] not in refs
            m['files'].append(extra)
            z.writestr(zipfile.ZipInfo(extra['entry'],(2026,1,1,0,0,0)),payload,compress_type=zipfile.ZIP_DEFLATED)
    with zipfile.ZipFile(prev) as src,zipfile.ZipFile(dest) as z:
        assert len(z.namelist())==len(refs)+2
        for f in m['files']:
            if f['kind']=='copy':assert sha(z.read(f['entry']))==f['sha256'].upper()
        changed={entry}
        if game=='crisol':changed.add('runtime/CrisolVR/install-manifest.json')
        assert {k for k in src.namelist() if z.read(k)!=src.read(k)}==changed
        expanded=sum(i.file_size for i in z.infolist())
    m.update(version=version,downloadBytes=dest.stat().st_size,expandedBytes=expanded,
             archiveSha256=sha(dest.read_bytes()),
             downloadUrl=f'https://github.com/trilex07/TrilexModInstaller/releases/download/{tag}/{newname}')
    save(out/'previous'/(newname+'.json'),old)
    save(out/'manifests'/(newname+'.json'),m)
    cache[name]=old,m
    print(key,newname,m['archiveSha256'][:12],flush=True)
    return m

parents=[]
for i in range(6):
    n='catalog' if i==0 else f'catalog-c{i+1}'
    p=base/(n+'.signed.json')
    subprocess.run([tools,'verify',p,'catalog/trusted-publisher.pem'],check=True)
    cat=json.loads(base64.b64decode(json.loads(p.read_bytes())['payload'],validate=True))
    assert cat['version']==f'1.1.{203+i}'
    parents.append((n,cat))
for i,(n,cat) in enumerate(parents):
    for g in cat['games']:
        if g['id'] not in games:
            continue
        for profile in [g,*(g.get('buildProfiles') or [])]:
            for j,m in enumerate(profile['modules']):
                if m['id']!='vr-core':
                    continue
                # Preserve the frozen pre-store BL3 fallback used by legacy clients.
                if g['id']=='borderlands3' and profile is g:
                    assert '20261207c' in m['downloadUrl']
                    continue
                profile['modules'][j]=package(g['id'],m)
    cat['version']=f'1.1.{209+i}'
    save(out/'unsigned'/(n+'.json'),cat)
assert len(cache)==13
