"""Run from the installer checkout. Inputs are verified previous release assets,
a directory of hash-pinned proxy DLLs, Installer.Tools and a fresh output directory.
Signing is separate. Older Trepang2/KF3 layouts and the legacy BL3 fallback stay frozen.
"""
import base64,copy,hashlib,json,subprocess,sys,zipfile
from pathlib import Path
assert __debug__
if not __debug__:raise SystemExit("Assertions required")
base,pins,tools,out=map(Path,sys.argv[1:5])
tag='vr-eye-tracking-20270101'
versions={'singularity':'v21-20270101','darkness2':'1.1.11-20270101','wonderlands':'1.1.12-20270101',
 'rapture':'0.1.3-20270101','trepang2':'0.2.8-epic-test-20270101','presequel':'0.1.12-20270101',
 'martha':'0.1.5-20270101','crisol':'0.9.3-20270101','killingfloor3':'0.3.7-20270101'}
sha=lambda data:hashlib.sha256(data).hexdigest().upper()
inputs=json.loads(pins.read_bytes())
def save(f,data):
 f.parent.mkdir(parents=True,exist_ok=True)
 f.write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
cache={}
def package(g,p,old):
 store=p if g in ('borderlands3','wonderlands') else ''
 if store=='wonderlands':store='steam'
 k=g+('-'+store if store else '')
 if k in cache:
  assert old==cache[k][0]
  return cache[k][1]
 file,digest=inputs[k]
 dll=Path(file).read_bytes()
 assert sha(dll)==digest and dll[:2]==b'MZ'
 machine=int.from_bytes(dll[int.from_bytes(dll[60:64],'little')+4:][:2],'little')
 assert machine==(332 if g in ('singularity','darkness2','presequel') else 34404)
 markers=['XR_EXT_eye_gaze_interaction','XR_FB_eye_tracking_social','xrGetEyeGazesFB','registryAndInit','playDot','bhaptics_library.dll']
 markers+={'darkness2':['TentacleTapThrow','DeferredGripRetry','TentacleControllerGuide','Darkness2VR-build:protected-native-v1'],
 'presequel':['event=txrfg_initialized','event=sim_directory_refused'],
 'singularity':['LaserSightStyle','LeftHanded','RecenterChord','TrackedSupportAim','TmdHolsterWrist','TmdValkyrieAttachmentOwnerFix'],
 'borderlands3':['WristHudAimReticle']}.get(g,[])
 for t in markers:assert t.encode() in dll or t.encode('utf-16le') in dll,(k,t)
 name=old['downloadUrl'].split('/')[-1]
 if store:assert '-'+store+'-' in name
 prev=base/name
 assert sha(prev.read_bytes())==old['archiveSha256'].upper()
 proxy={'singularity':'d3d9.dll','darkness2':'d3d9.dll','presequel':'d3d9.dll','killingfloor3':'kf3vr.dll','rapture':'dinput8.dll','crisol':'version.dll'}.get(g,'xinput1_3.dll')
 m=copy.deepcopy(old)
 refs={f['entry']:f for f in m['files'] if f['kind']=='copy'}
 entry,=[e for e in refs if e.split('/')[-1]==proxy]
 target=out/'packages'/(k+'-vr-core-gaze-20270101.zip')
 target.parent.mkdir(parents=True,exist_ok=True)
 with zipfile.ZipFile(prev) as src,zipfile.ZipFile(target,'x',zipfile.ZIP_DEFLATED) as dst:
  assert sorted(refs)==sorted(src.namelist())
  for n in src.namelist():
   data=src.read(n)
   assert sha(data)==refs[n]['sha256'].upper(),n
   if n==entry:data=dll;refs[n]['sha256']=sha(data)
   dst.writestr(zipfile.ZipInfo(n,(2027,1,1,0,0,0)),data,compress_type=zipfile.ZIP_DEFLATED)
 with zipfile.ZipFile(prev) as src,zipfile.ZipFile(target) as dst:
  assert {n for n in dst.namelist() if src.read(n)!=dst.read(n)}=={entry}
  assert all(sha(dst.read(n))==refs[n]['sha256'].upper() for n in dst.namelist())
  m['expandedBytes']=sum(x.file_size for x in dst.infolist())
 version=old['version'].replace('2026.12.27-','2027.01.01-') if g=='borderlands3' else versions[g]
 assert version!=old['version']
 m.update(version=version,downloadBytes=target.stat().st_size,archiveSha256=sha(target.read_bytes()),downloadUrl=f'https://github.com/trilex07/TrilexModInstaller/releases/download/{tag}/{target.name}')
 save(out/'previous'/(k+'.json'),old);save(out/'modules'/(k+'.json'),m)
 cache[k]=(old,m)
 print(k,old['version'],version,len(refs)-1,'unchanged',flush=True)
 return m
for i in [10,9,8]:
 path=base/f'catalog-c{i}.signed.json'
 subprocess.run([tools,'verify',path,'catalog/trusted-publisher.pem'],check=True,stdout=subprocess.DEVNULL)
 c=json.loads(base64.b64decode(json.loads(path.read_bytes())['payload'],validate=True))
 assert c['version']==f'1.1.{228+i}'
 for game in c['games']:
  g=game['id']
  if i<10 and g in ('trepang2','killingfloor3'):continue
  for profile in [game]+(game.get('buildProfiles') or []):
   if profile is game and g=='borderlands3':continue
   for j,m in enumerate(profile['modules']):
    if m['id']=='vr-core':profile['modules'][j]=package(g,profile['id'],m)
 c['version']=f'1.1.{231+i}'
 save(out/'unsigned'/f'catalog-c{i}.json',c)
assert len(cache)==12
