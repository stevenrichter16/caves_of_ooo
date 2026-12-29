from field import *
import subprocess
D=[]
for fn in subprocess.check_output(['rg','-l','-g','Quick.json','Overworld.2.6.0','..'],text=True).splitlines():
 q=Path(fn).parent.parent
 if not q.name or ' ' in fn:continue
 try:
  meta=json.loads(Path(fn).read_text());raw=__import__('gzip').open(Path(fn).with_name('Quick.sav.gz'),'rb').read()
  if b'RainCollector' not in raw:continue
  a=read(q);p=a['pid'];f=a['field_ref'];pk=[(i,bp,f(b,'Charges') if bp and 'skin' in bp.lower() else f(b,'Volume'),b'water' in b) for i,bp,b in a['entries'].values() if f(b,'InInventory')==p and ('flask' in bp.lower() or 'skin' in bp.lower() or 'vial' in bp.lower())]
  if pk and entities(a,'CampAwning'): D.append((meta['Turn'],str(q),a['cells'][p],pk))
 except Exception:pass
for k in sorted(D):print(*k)
