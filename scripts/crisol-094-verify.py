"""verify.py TAG local|draft|public: the new asset set against the live parent. Only Crisol may differ."""
import base64,hashlib,json,subprocess,sys,zipfile
from pathlib import Path
TAG,mode=sys.argv[1:3]; R=Path(__file__).resolve().parent; U=R/'up'; P=R/'parent'; REPO='trilex07/TrilexModInstaller'; PARENT=(R/'parent.txt').read_text(); W=R.parent/'installer'; NOTES=W/'docs/releases/crisol-0.9.4.md'
VER='0.9.4-20270101'; Z='TrilexModInstaller-win-x64.zip'; NEW={f'crisol-vr-core-{VER}.zip',f'crisol-vr-core-{VER}-c6.zip'}; CH=('c6','c8','c9','c10')
sha=lambda p:hashlib.file_digest(open(p,'rb'),'sha256').hexdigest(); dec=lambda b:json.loads(base64.b64decode(json.loads(b)['payload'],validate=True))
view=lambda *t:json.loads(subprocess.check_output(['gh','release','view',*t,'-R',REPO,'--json','assets,tagName,url,isDraft,isPrerelease,name,body,targetCommitish,publishedAt'],encoding='utf-8'))
assets=lambda o:{a['name']:(a['digest'],a['size']) for a in o['assets']}
want={p.name:('sha256:'+sha(p),p.stat().st_size) for p in U.iterdir()}; old=assets(view(PARENT)); L,=(n for n in old if n.startswith('Trilex-Mod-Installer-'))
assert set(want)==set(old)|NEW,set(want)^set(old); changed={n for n in old if want[n]!=old[n]}
assert changed=={f'catalog-{c}.signed.json' for c in CH}|{'SHA256SUMS.txt',Z,L,'installer-update.signed.json'},changed
assert want[Z]==want[L]; assert want['SkiJumpingTX-Setup.exe'][0].startswith('sha256:fd20f69b')
assert dec((U/'installer-update.signed.json').read_bytes())=={'schemaVersion':1,'version':L.split('-')[3],'sha256':sha(U/Z).upper(),'downloadBytes':want[Z][1],'downloadUrl':f'https://github.com/{REPO}/releases/download/{TAG}/{Z}'}
with zipfile.ZipFile(P/Z) as p,zipfile.ZipFile(U/Z) as q:
    assert p.namelist()==q.namelist() and {n for n in p.namelist() if p.read(n)!=q.read(n)}=={'catalog.signed.json','packages/crisol/vr-core.zip','SHA256SUMS.txt'}
    assert q.read('catalog.signed.json')==(U/'catalog-c10.signed.json').read_bytes() and q.read('packages/crisol/vr-core.zip')==(U/f'crisol-vr-core-{VER}.zip').read_bytes()
    assert all(hashlib.sha256(q.read(n)).hexdigest()==h for h,n in (l.split('  ') for l in q.read('SHA256SUMS.txt').decode().splitlines()))
assert dict(reversed(l.split('  ')) for l in (U/'SHA256SUMS.txt').read_text().splitlines())=={n:v[0][7:] for n,v in want.items() if n!='SHA256SUMS.txt'}
v={}
for c in CH:
    a,b=dec((P/f'catalog-{c}.signed.json').read_bytes()),dec((U/f'catalog-{c}.signed.json').read_bytes()); va,vb=(int(x.pop('version').split('.')[2]) for x in (a,b)); assert vb>va; v[c]=vb
    ga,gb=([g for g in x['games'] if g['id']=='crisol'][0] for x in (a,b)); ma,mb=ga.pop('modules'),gb.pop('modules'); assert a==b,c
    m,=mb; f=m['downloadUrl'].split('/')[-1]; assert f in NEW and m['version']==VER and m['archiveSha256'].upper()==sha(U/f).upper() and m['downloadUrl']==f'https://github.com/{REPO}/releases/download/{TAG}/{f}' and m['downloadBytes']==want[f][1]
    assert {x['path'] for x in m['files']}=={x['path'] for x in ma[0]['files']},c; assert {k for k in m if k!='files' and m[k]!=ma[0][k]}<={'version','downloadUrl','archiveSha256','downloadBytes','expandedBytes'}
assert v['c6']<v['c8']<v['c9']<v['c10'] and v['c6']>max(int(dec(q.read_bytes())['version'].split('.')[2]) for q in P.glob('catalog-1.*.signed.json'))
for n in NEW: subprocess.run([sys.executable,str(R.parent/'src/tools/check_player_package.py'),str(U/n)],check=True)
if mode!='public': assert view()['tagName']==PARENT,'Another release changed Latest'
if mode!='local':
    cur=view(TAG) if mode=='draft' else view(); (R/f'{mode}-github.json').write_text(json.dumps(cur,indent=2),encoding='utf-8')
    assert cur['tagName']==TAG and cur['isDraft']==(mode=='draft') and not cur['isPrerelease'] and cur['targetCommitish']==subprocess.check_output(['git','-C',str(W),'rev-parse','HEAD'],text=True).strip()
    assert cur['body'].replace('\r\n','\n').strip()==NOTES.read_text(encoding='utf-8').strip() and cur['body'].strip().endswith('Support me: https://www.paypal.me/trilex007'); assert assets(cur)==want; print(cur['url'],cur['publishedAt'])
print('PASS',mode,len(want),'assets, catalogs',v,'changed',sorted(changed),'new',sorted(NEW))
