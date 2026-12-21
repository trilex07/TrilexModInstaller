"""Repackage a signed public BL3 archive set. Keep all other games and store-specific files."""
import argparse, base64, copy, hashlib, json, shutil, zipfile, subprocess
from pathlib import Path
def digest(b):
    return hashlib.sha256(b).hexdigest()
def decode(p):
    return json.loads(base64.b64decode(json.loads(p.read_bytes())['payload']))
def profiles(cat):
    return next(g for g in cat['games'] if g['id']=='borderlands3')['buildProfiles']

opts = dict(RigidCameraHoldYaw=1, RigidSyncHeading=1, WristHudLootClip=1, WristHudCacheRoots=1,
            WristHudLootCrosshairCut=1, WristHudHideHitDirection=1, WorldTargetHealth=1,
            MissionArrow=1, MissionArrowText=1, MissionArrowTextScale=200, MissionMarker=1,
            MissionArrowLocal=1, MissionStableQuads=1, WristHudDamageCorners=1, NoScreenParticles=1,
            VrHaptics=1, VrHapticFieldIndex=1, VrDamageTrails=1, VrDamageHideArrows=1,
            ScreenOnlyStaleMs=1000, XrPresenterPacePairs=1, XrFrameGenTimedBlend=1,
            XrHsfgFarSilhouetteDamp=1, XrHsfgReleaseVacatedNear=1)
parser=argparse.ArgumentParser(description=__doc__)
for name in ('root','previous','tools'):
    parser.add_argument('--'+name,required=True,type=Path)
for store in ('steam','epic'):
    parser.add_argument('--'+store,type=Path)
versions=parser.add_mutually_exclusive_group()
versions.add_argument('--positional',action='store_true',help='Ship opt-in positional HSFG on all five installer channels')
versions.add_argument('--iron-bear',action='store_true',help='Update BL3 2026.12.18b to 2026.12.20 with unchanged installer profiles')
versions.add_argument('--auto-resolution',action='store_true',help='Use OpenXR eye size in the 2026.12.18b profiles and reuse the verified 2026.12.18 ZIPs')
versions.add_argument('--currency',action='store_true',help='Update BL3 2026.12.13 to 2026.12.18 on installer 1.1.14')
versions.add_argument('--inventory',action='store_true',help='Repackage 2026.12.12b for installer 1.1.14')
versions.add_argument('--feedback',action='store_true',help='Update only the DLLs from 2026.12.12 to 2026.12.12b')
args=parser.parse_args()
old_version,version=('2026.12.12','2026.12.12b') if args.feedback else ('2026.12.09c','2026.12.12')
base=120 if args.feedback else 112
tag='installer-1.1.13'
if args.auto_resolution:
    if args.steam or args.epic:
        parser.error('This profile-only update cannot replace game DLLs')
    old_version,version,base,tag='2026.12.18','2026.12.18b',136,'installer-1.1.14-bl3-20261218b'
elif not args.steam or not args.epic:
    parser.error('Both --steam and --epic are required for DLL updates')
elif args.positional:
    old_version,version,base,tag='2026.12.20','2026.12.22',164,'installer-1.1.15-bl3-20261222'
    # The VR switch gates both steps. A refresh can only be offered inside a requested
    # positional slot. Turning on that one switch selects the tested camera path.
    opts=dict(XrHsfgPositionalReprojection=0, XrHsfgPositionalRefresh=1)
    if not __debug__:
        parser.error('Run with assertions enabled')
    if args.steam.read_bytes()==args.epic.read_bytes():
        parser.error('Separate Steam and Epic DLLs are required')
elif args.iron_bear:
    old_version,version,base,tag='2026.12.18b','2026.12.20',140,'installer-1.1.14-bl3-20261220'
elif args.currency:
    old_version,version,base,tag='2026.12.13','2026.12.18',132,'installer-1.1.14'
elif args.inventory:
    old_version,version,base,tag='2026.12.12b','2026.12.13',124,'installer-1.1.14'
if args.feedback or args.inventory or args.currency or args.iron_bear:
    opts={}  # Keep the existing gesture bindings and player INI defaults.

root=args.root.resolve()
dist=root/'packages'
dist.mkdir(exist_ok=True)
dest=root/'catalogs'
dest.mkdir(exist_ok=True)
packed={}
parents=(159,160,161,162,164) if args.positional else tuple(base+i for i in range(1,5))
for channel,parent in enumerate(parents,1):
    tail='-nodlss' if channel==1 else ''
    name=('catalog' if channel==1 else f'catalog-c{channel}')+'.signed.json'
    live=root/'live'/name
    subprocess.run([args.tools,'verify',live,'catalog/trusted-publisher.pem'],check=True)
    old=decode(live)
    assert old['version']==f'1.1.{parent}'
    cat=copy.deepcopy(old)
    cat['version']=f'1.1.{(base if args.positional else base+4)+channel}'
    assert {p['id'] for p in profiles(cat)}=={'steam','epic'}
    for profile in profiles(cat):
        store=profile['id']
        [mod]=profile['modules']
        previous=args.previous/f'borderlands3-vr-{store}-{old_version.replace(".","")}{tail}.zip'
        assert mod['downloadUrl'].endswith('/'+previous.name)
        assert mod['archiveSha256'].lower()==digest(previous.read_bytes())
        key=store+tail
        if key in packed:
            before,after=packed[key]
            assert before==mod
            profile['modules']=[after]
            continue
        before=copy.deepcopy(mod)
        if args.auto_resolution:
            # Settings live in signed catalogs. The binaries and assets are unchanged.
            [ini]=[f['iniValues'] for f in mod['files'] if f['kind']=='ini']
            if (ini.get('Experimental/XrEyeWidth')!='2750' or
                    ini.get('Experimental/StereoEyeSizedTarget')!='1' or
                    not mod['version'].startswith(old_version+'-')):
                raise ValueError(f'Unexpected profile in {name} for {store}')
            ini['Experimental/XrEyeWidth']='0'
            mod['version']=version+mod['version'][len(old_version):]
            archive=dist/previous.name.replace('20261218','20261218b')
            mod['downloadUrl']=f'https://github.com/trilex07/TrilexModInstaller/releases/download/{tag}/{archive.name}'
            shutil.copyfile(previous,archive)
            if digest(archive.read_bytes())!=mod['archiveSha256'].lower():
                raise ValueError('Package hash mismatch: '+archive.name)
            Path(str(archive)+'.module.json').write_text(json.dumps(mod,ensure_ascii=False,indent=2),encoding='utf-8')
            packed[key]=before,mod
            continue
        work=root/key
        stage=work/'stage'
        stage.mkdir(parents=True,exist_ok=True)
        dll=getattr(args,store).read_bytes()
        assert b'SIM_WALK_ONLY' not in dll and b'LABONLY' not in dll
        for switch in ('RigidSyncHeading','MissionArrowText','XrFoveatedDLAA','VrDamageTrails'):
            assert switch.encode('utf-16-le') in dll
        if args.inventory or args.currency:
            assert b"hold -> inventory requested" in dll
        if args.feedback or args.inventory or args.currency or args.iron_bear or args.positional:
            for setting in ('SeatedMode','SeatedBeltBelowCm','ShoulderWeaponSwitch'):
                assert setting.encode('utf-16-le') in dll
        if args.iron_bear or args.positional:
            if b'Iron Bear exit weapon axis' not in dll or 'XrFoveatedDLSS5'.encode('utf-16-le') not in dll:
                raise ValueError(f'Missing BL3 2026.12.20 features in {store} binary')
        if args.positional:
            for setting in (*opts, 'Positional reprojection ON','Positional reprojection OFF'):
                assert setting.encode('utf-16-le') in dll
            assert b'xr positional applied=' in dll and b'refreshed=%llu' in dll
            assert f'store={store.title()} pid='.encode('ascii') in dll
        if args.currency or args.iron_bear or args.positional:
            assert b"uiStencil=" in dll and b"DX12 VRS" in dll
        swaps=0
        with zipfile.ZipFile(previous) as z:
            for f in mod['files']:
                if f['kind']!='copy':
                    continue
                entry=f['entry']
                data=z.read(entry)
                assert digest(data)==f['sha256'].lower()
                if entry=='runtime/xinput1_3.dll':
                    swaps+=1
                    data=dll
                    f['sha256']=digest(data)
                out=(stage/entry).resolve()
                assert out.is_relative_to(stage)
                out.parent.mkdir(parents=True,exist_ok=True)
                out.write_bytes(data)
        assert swaps==1
        [ini]=[f['iniValues'] for f in mod['files'] if f['kind']=='ini']
        assert all(ini['Experimental/'+k]=='1' for k in ('RigidGameplayCamera','MoveRelativeToHead','BodyFollowHeadYaw'))
        if args.inventory or args.currency:
            assert all(ini['Experimental/'+k]=='1' for k in ('BWeaponButton','WeaponWheel','DriveXrInput','ObservePresent','UseD3D12'))
        if args.currency:
            assert all(ini['Experimental/'+k]=='1' for k in ('CanvasUiToBackbuffer','WristHudLootClip'))
        for k,v in opts.items():
            assert ini.get('Experimental/'+k)==('0' if k=='XrHsfgFarSilhouetteDamp' else None)
            ini['Experimental/'+k]=str(v)
        if not tail and not (args.feedback or args.inventory or args.currency or args.iron_bear or args.positional):
            ini['Experimental/XrFoveatedDLAAArea']='36'
        mod['version']=mod['version'].replace(old_version,version)
        assert mod['version'].startswith(version+'-')
        archive=dist/previous.name.replace(old_version.replace('.',''),version.replace('.',''))
        mod.update(downloadUrl='https://github.com/trilex07/TrilexModInstaller/releases/download/'+tag+'/'+archive.name,
                   archiveSha256='',expandedBytes=0,downloadBytes=0)
        source=work/'module.json'
        source.write_text(json.dumps(mod,ensure_ascii=False,indent=2),encoding='utf-8')
        subprocess.run([args.tools,'pack',source,stage,archive],check=True)
        after=json.loads(Path(str(archive)+'.module.json').read_bytes())
        if args.iron_bear or args.positional:
            [original]=[f['iniValues'] for f in before['files'] if f['kind']=='ini']
            [current]=[f['iniValues'] for f in after['files'] if f['kind']=='ini']
            expected={**original,**{'Experimental/'+key:str(value) for key,value in opts.items()}}
            if current!=expected or current.get('Experimental/XrEyeWidth')!='0':
                raise ValueError(f'Unexpected profile change for {store} in {name}')
            with zipfile.ZipFile(previous) as a, zipfile.ZipFile(archive) as b:
                if set(a.namelist())!=set(b.namelist()) or b.read('runtime/xinput1_3.dll')!=dll:
                    raise ValueError(f'Unexpected payload for {store} in {name}')
                for path in a.namelist():
                    if path!='runtime/xinput1_3.dll' and a.read(path)!=b.read(path):
                        raise ValueError(f'Unexpected change to {path} in {name}')
        profile['modules']=[after]
        packed[key]=before,after
        print(archive.name,digest(archive.read_bytes()))
    (dest/name.replace('.signed.', '.unsigned.')).write_text(json.dumps(cat,ensure_ascii=False,indent=2),encoding='utf-8')
assert len(packed)==4
