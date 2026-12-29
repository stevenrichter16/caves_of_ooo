from reply import *
from pathlib import Path
def found():
 for e in sorted(r.glob('*/end.txt')):
  if not e.parent.name.startswith(('fresh-','reply-')):continue
  t=e.read_text()
  if any('You (Rejoinder)' in l and (' (southeast)' in l or ' (south)' in l) for l in brief(t)) and (r/(e.parent.name+'-again')/'continued.txt').exists():return e.parent.name
for i in range(1,7):
 if found():break
 w='reply-'+str(i)
 if (r/w).exists():continue
 b=replay(w,near,'tap Period' if i%2 else 'flask',True)
 if mode(b)=='Normal':back(w)
print('counter in',found(),flush=True)
