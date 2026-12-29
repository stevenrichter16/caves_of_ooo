from pathlib import Path
import sys,json
d=Path(__file__).parent
def focus(path):
 txt=(d/(path+'.txt')).read_text()
 return next(l[6:] for l in txt.splitlines() if l.startswith('focus='))
for part in ['aim/body','aim/ground','shop/on','shop/beside','shop/behind','cover/clear','cover/hidden','west/beyond','pad/tile']:
 t='fit-'+part
 if not (d/(t+'.txt')).exists():continue
 s=focus(t);print(part,'cancel' in s or 'B:' in s, s.split('1 action.')[-1][:202])
