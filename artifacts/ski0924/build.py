"""Builds and bundles both installers on top of the live release installer-1.1.38, mirrored by pobierz.py. python -B build.py"""
import base64,hashlib,json,os,re,shutil,subprocess,sys,zipfile
from pathlib import Path
W=Path('D:/projekty/installer-ski-0921');A=W/'artifacts/ski0924';UP=Path('D:/projekty/installer-ski-0921/artifacts/latest-installer-1.1.38')
P=Path('D:/skoki-robocze/wydanie-0924/Packages');V='9.2.4';IV='1.1.39'
def sha(f):
    with open(f,'rb') as s:return hashlib.file_digest(s,'sha256').hexdigest()
raw=lambda b:hashlib.sha256(b).hexdigest()
# hashes of the two game archives
s=W/'src/Trilex.Installer.Core/SkiJumpingTx.cs';t=s.read_text('utf8')
for field,k in(('ArchiveSha256','Win64'),('RadioSha256','TXRadio')):
    z=P/f'SkiJumpingTX-{V}-{k}.zip';h=sha(z);assert h==Path(str(z)+'.sha256').read_text().split()[0] and z.stat().st_size<2**31
    t,n=re.subn(field+r' = "[A-F0-9]{64}"',f'{field} = "{h.upper()}"',t);assert n==1
s.write_text(t,'utf8',newline='')
tmp=A/'tmp';tmp.mkdir(exist_ok=True)
env=dict(os.environ,DOTNET_NOLOGO='1',DOTNET_CLI_TELEMETRY_OPTOUT='1',DOTNET_GENERATE_ASPNET_CERTIFICATE='false',DOTNET_CLI_HOME=str(tmp),TEMP=str(tmp),TMP=str(tmp),DOTNET_BUNDLE_EXTRACT_BASE_DIR=str(tmp/'bundle'),
    TRILEX_HOME=str(tmp/'home'),TRILEX_TEST_ROOT=str(A/'fixtures'),NUGET_PACKAGES=str(Path.home()/'.nuget/packages'),SKITX_TEST_REMOTE='0',SKITX_TEST_ZIP=str(P/f'SkiJumpingTX-{V}-Win64.zip'))
def cmd(name,*a,limit=1500):
    log=A/(name+'.log')
    with log.open('wb') as o:r=subprocess.run([str(x) for x in a],cwd=W,env=env,stdout=o,stderr=subprocess.STDOUT,timeout=limit).returncode
    print(name,r,flush=True)
    if r:print(log.read_text('utf8','replace')[-2500:]);sys.exit(r)
common=['-c','Release','-p:NuGetAudit=false','-p:UseSharedCompilation=false']
T='tests/Trilex.Installer.Tests'
cmd('build','dotnet','build',T,*common);cmd('tests','dotnet',f'{T}/bin/Release/net10.0/Trilex.Installer.Tests.dll')
for pr,exe in(('src/Trilex.Installer.Desktop','TrilexModInstaller.exe'),('src/Trilex.SkiJumping.Setup','SkiJumpingTX-Setup.exe')):
    n=Path(pr).name;out=A/n
    cmd(n,'dotnet','publish',pr,*common,'-r','win-x64','--self-contained','true','-p:PublishSingleFile=true','-p:IncludeNativeLibrariesForSelfExtract=true','-p:EnableCompressionInSingleFile=true','-p:DebugType=embedded','-o',out)
    cmd(n+'-smoke',out/exe,'--ski-smoke',A/(n+'-smoke'))
# bundle: the live program archive with the new program, the live catalog and the Killing Floor package that catalog names
O=A/'up';shutil.rmtree(O,ignore_errors=True);O.mkdir();main='TrilexModInstaller-win-x64.zip'
cat=(UP/'catalog-c10.signed.json').read_bytes()
new={'TrilexModInstaller.exe':(A/'Trilex.Installer.Desktop/TrilexModInstaller.exe').read_bytes(),'catalog.signed.json':cat}
with zipfile.ZipFile(UP/main) as src,zipfile.ZipFile(O/main,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as dst:
    sums=''
    for n in src.namelist():
        if n=='SHA256SUMS.txt':continue
        b=new.get(n) or src.read(n);sums+=raw(b)+'  '+n+'\n';dst.writestr(n,b)
    dst.writestr('SHA256SUMS.txt',sums.encode())
doc=json.loads(base64.b64decode(json.loads(cat)['payload']))
want={m['archiveSha256'].lower():(g['id'],m['version']) for g in doc['games'] for m in g['modules'] if m.get('archiveSha256')}
with zipfile.ZipFile(O/main) as z:
    for n in z.namelist():
        if n.startswith('packages/'):print('bundled',n,want.get(raw(z.read(n)),'NOT IN CATALOG'))
print('catalog',doc['version'],[g['id'] for g in doc['games']])
os.link(O/main,O/f'Trilex-Mod-Installer-{IV}-win-x64.zip');shutil.copy2(A/'Trilex.SkiJumping.Setup/SkiJumpingTX-Setup.exe',O)
assert (O/main).stat().st_size>.95*(UP/main).stat().st_size,'smaller than the live program: PSVR2 Toolkit archives?'
for f in UP.iterdir():
    if (O/f.name).exists() or f.name in('SHA256SUMS.txt','installer-update.signed.json') or f.name.startswith('Trilex-Mod-Installer-'):continue
    os.link(f,O/f.name)
# self-update manifest, still unsigned
(A/'installer-update.json').write_bytes(json.dumps({'sha256':sha(O/main).upper(),'downloadUrl':f'https://github.com/trilex07/TrilexModInstaller/releases/download/installer-{IV}/{main}','schemaVersion':1,'downloadBytes':(O/main).stat().st_size,'version':IV},separators=(',',':')).encode()+b'\r\n')
print('BUNDLE OK',[(f.name,f.stat().st_size) for f in O.iterdir()])

# everything the catalog fetches from the latest release has to be in this one
need={m['downloadUrl'].rsplit('/',1)[1]:m.get('archiveSha256','').lower() for g in doc['games'] for m in g['modules'] if '/releases/latest/download/' in (m.get('downloadUrl') or '')}
for n,h in need.items():assert sha(O/n)==h,n
gone=[f.name for f in UP.iterdir() if not (O/f.name).exists()]
print('LATEST OK',sorted(need),'not carried over:',gone)
