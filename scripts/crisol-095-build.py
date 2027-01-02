"""Mod-only release of Crisol 0.9.5 on top of the live Latest release. Changes Crisol in c6, c8, c9, c10 and in the installer ZIP, nothing else.
build.py TAG: unsigned catalogs in rc/; build.py TAG bundle: after signing, the asset set in up/."""
import base64,hashlib,json,os,shutil,sys,zipfile
from pathlib import Path
R=Path(__file__).resolve().parent; P=R/'parent'; RC=R/'rc'; UP=R/'up'; TAG=sys.argv[1]; REPO='trilex07/TrilexModInstaller'
VERSION='0.9.5-20270102'; Z='TrilexModInstaller-win-x64.zip'; sha=lambda b:hashlib.sha256(b).hexdigest()
dec=lambda p:json.loads(base64.b64decode(json.loads(p.read_bytes())['payload'],validate=True))
mods={n:json.loads((R/'packages'/f'crisol-vr-core-0.9.5-20270102{s}.module.json').read_bytes()) for n,s in (('c6','-c6'),('c8',''),('c9',''),('c10',''))}
for m in mods.values(): assert m['version']==VERSION and f'/download/{TAG}/' in m['downloadUrl']
if len(sys.argv)==2:
    shutil.rmtree(RC,ignore_errors=True); RC.mkdir()
    # The newest number of the live release is the base. c6 < c8 < c9 < c10, because every installer takes the highest catalog it knows.
    top=max(int(dec(p)['version'].split('.')[2]) for p in P.glob('catalog*.signed.json'))
    for i,(n,m) in enumerate(mods.items(),1):
        c=dec(P/f'catalog-{n}.signed.json'); g,=(g for g in c['games'] if g['id']=='crisol'); assert [x['id'] for x in g['modules']]==['vr-core']
        old=(c['version'],g['modules'][0]['version']); g['modules']=[m]; c['version']=f'1.1.{top+i}'
        (RC/f'catalog-{n}.json').write_text(json.dumps(c,ensure_ascii=False,indent=2)+'\n',encoding='utf-8'); print(n,*old,'->',c['version'],VERSION)
else:
    shutil.rmtree(UP,ignore_errors=True); UP.mkdir(); alias,=P.glob('Trilex-Mod-Installer-*-win-x64.zip'); iv=alias.name.split('-')[3]
    skip={f'catalog-{n}.signed.json' for n in mods}|{'SHA256SUMS.txt',Z,alias.name,'installer-update.signed.json'}
    for p in P.iterdir():
        if p.name not in skip: os.link(p,UP/p.name)
    for n in mods: os.link(RC/f'catalog-{n}.signed.json',UP/f'catalog-{n}.signed.json')
    for p in (R/'packages').glob('*.zip'): os.link(p,UP/p.name)
    new={'catalog.signed.json':(RC/'catalog-c10.signed.json').read_bytes(),'packages/crisol/vr-core.zip':(R/'packages/crisol-vr-core-0.9.5-20270102.zip').read_bytes()}
    with zipfile.ZipFile(P/Z) as a,zipfile.ZipFile(UP/Z,'x',zipfile.ZIP_DEFLATED,compresslevel=6) as b:
        sums=[l.split('  ') for l in a.read('SHA256SUMS.txt').decode().splitlines()]; assert {n for _,n in sums}|{'SHA256SUMS.txt'}==set(a.namelist()) and set(new)<=set(a.namelist())
        out=''
        for h,n in sums:
            d=a.read(n); assert sha(d)==h,n
            d=new.get(n,d); b.writestr(n,d); out+=f'{sha(d)}  {n}\n'
        b.writestr('SHA256SUMS.txt',out.encode())
    os.link(UP/Z,UP/alias.name); d=(UP/Z).read_bytes()
    (RC/'update.json').write_text(json.dumps(dict(schemaVersion=1,version=iv,sha256=sha(d).upper(),downloadBytes=len(d),downloadUrl=f'https://github.com/{REPO}/releases/download/{TAG}/{Z}')))
    print('installer ZIP',iv,len(d),sha(d))
