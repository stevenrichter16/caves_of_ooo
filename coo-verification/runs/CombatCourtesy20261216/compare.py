from reply import *
from pathlib import Path
for e in sorted(r.glob('*/end.txt')):
 w=e.parent.name
 if not w.startswith(('fresh-','reply-','last')):continue
 t=e.read_text()
 cont=r/(w+'-again')/'continued.txt'
 print(w,place(t),mode(t),'continued',cont.exists())
 if cont.exists():
  q=cont.read_text()
  assert place(q)==place(t) and packline(q)==packline(t)
  assert [i for i in watch(t) if i.startswith('actor:')]==[i for i in watch(q) if i.startswith('actor:')],(watch(t),watch(q))
  assert brief(t)[-3:]==brief(q)[-3:] or brief(t)[-3:]==brief(q)[-4:-1],(brief(t)[-4:],brief(q)[-5:])
 else:continue
 initial=brief((e.parent/'initial.txt').read_text())
 new=brief(t)
 for n0 in range(min(len(new),len(initial)),0,-1):
  if new[:n0]==initial[-n0:]:new=new[n0:];break
 print(*new,sep='\n')
 print('actors',*watch(t)[:3])
 print('contacts',*contacts(w)[:3])
