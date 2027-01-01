"""Mirrors the live Latest release of the installer: unchanged files come from the copy on disk, the rest is downloaded and checked."""
import hashlib,json,os,subprocess
from pathlib import Path
A=Path('D:/projekty/installer-ski-0921/artifacts');R='trilex07/TrilexModInstaller'
sha=lambda f:hashlib.file_digest(open(f,'rb'),'sha256').hexdigest()
r=json.loads(subprocess.check_output(['gh','release','view','-R',R,'--json','tagName,assets']))
tag=r['tagName'];new=A/('latest-'+tag[-8:]+'-kf3');new.mkdir(exist_ok=True)
old={sha(f):f for d in A.glob('latest-*') if d!=new for f in d.iterdir()}
for a in r['assets']:
    f=new/a['name'];h=a['digest'].split(':')[1]
    if f.exists() and sha(f)==h:continue
    if h in old:os.link(old[h],f)
    else:subprocess.check_call(['gh','release','download',tag,'-R',R,'-p',a['name'],'-D',str(new),'--clobber']);print('new',a['name'])
    assert sha(f)==h,a['name']
print('MIRROR OK',tag,len(r['assets']),new)
