"""Crisol 0.9.5 in installer format, from the tested pkg095. c6 = without the TactSuit library, which installer 1.1.18 does not accept."""
import base64,hashlib,json,shutil,subprocess,sys,zipfile
from pathlib import Path
R=Path(__file__).resolve().parent; PKG=R.parent/'pkg095'; TAG=sys.argv[1]; T='D:/projekty/installer-1118-1225/src/Trilex.Installer.Tools/bin/Release/net10.0/Trilex.Installer.Tools.exe'
VERSION='0.9.5-20270102'; sha=lambda d:hashlib.sha256(d).hexdigest().upper()
old=next(m for g in json.loads(base64.b64decode(json.loads((R/'parent/catalog-c10.signed.json').read_bytes())['payload']))['games'] if g['id']=='crisol' for m in g['modules'])
by={f['path']:f for f in old['files']}; files={p.relative_to(PKG).as_posix():p.read_bytes() for p in PKG.rglob('*') if p.is_file()}
assert set(by)==set(files),set(by)^set(files)
for name,skip in (('crisol-vr-core-0.9.5-20270102.zip',False),('crisol-vr-core-0.9.5-20270102-c6.zip',True)):
    w=R/'pack'/name[:-4]; shutil.rmtree(w,ignore_errors=True); w.mkdir(parents=True); (R/'packages').mkdir(exist_ok=True); (R/'packages'/name).unlink(missing_ok=True)
    m=json.loads(json.dumps(old)); m['files']=[f for f in m['files'] if not (skip and '/TrilexVest/' in f['path'])]
    for f in m['files']:
        d=files[f['path']]; f['sha256']=sha(d); p=w/'stage'/f['entry']; p.parent.mkdir(parents=True,exist_ok=True); p.write_bytes(d)
    m.update(version=VERSION,downloadUrl=f'https://github.com/trilex07/TrilexModInstaller/releases/download/{TAG}/{name}',archiveSha256='',downloadBytes=0,expandedBytes=0)
    (w/'module.json').write_text(json.dumps(m,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    z=R/'packages'/name; subprocess.run([T,'pack',str(w/'module.json'),str(w/'stage'),str(z)],check=True,stdout=subprocess.DEVNULL)
    q=Path(str(z)+'.module.json'); m=json.loads(q.read_bytes()); q.replace(R/'packages'/(name[:-4]+'.module.json'))
    with zipfile.ZipFile(z) as a: assert sorted(a.namelist())==sorted(f['entry'] for f in m['files']) and all(sha(a.read(f['entry']))==f['sha256'].upper() for f in m['files'])
    assert m['archiveSha256'].upper()==sha(z.read_bytes()) and m['downloadBytes']==z.stat().st_size and m['version']==VERSION
    subprocess.run([sys.executable,str(R.parent/'src/tools/check_player_package.py'),str(z)],check=True); shutil.rmtree(w)
    print(name,len(m['files']),'files',z.stat().st_size,sha(z.read_bytes()))
