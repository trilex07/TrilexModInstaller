"""Every asset of the live Latest release in parent/, each checked against GitHub's SHA-256. Hard links where another checkout has the same file."""
import hashlib,json,os,subprocess
from pathlib import Path
R=Path(__file__).resolve().parent; P=R/'parent'; REPO='trilex07/TrilexModInstaller'
live=json.loads(subprocess.check_output(['gh','release','view','-R',REPO,'--json','tagName,assets'],encoding='utf-8'))
want={a['name']:(a['digest'][7:],a['size']) for a in live['assets']}
sha=lambda p:hashlib.file_digest(open(p,'rb'),'sha256').hexdigest()
P.mkdir(exist_ok=True)
for p in P.iterdir():
    if p.name not in want or sha(p)!=want[p.name][0]: p.unlink()
places=[Path('D:/projekty/installer-1118-1225/artifacts/kf3/up'),Path('D:/projekty/installer-ski-0921/artifacts/latest-20270101-kf3')]
for n,(h,s) in sorted(want.items()):
    if (P/n).exists(): continue
    for d in places:
        q=d/n
        if q.is_file() and q.stat().st_size==s and sha(q)==h: os.link(q,P/n); break
    else:
        print('download',n,s); subprocess.run(['gh','release','download',live['tagName'],'-R',REPO,'-p',n,'-D',str(P)],check=True); assert sha(P/n)==h
(R/'parent.txt').write_text(live['tagName'])
print(live['tagName'],len(list(P.iterdir())),'of',len(want))
