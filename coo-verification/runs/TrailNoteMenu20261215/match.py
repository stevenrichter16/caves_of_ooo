from shore import *
def cursor(w):
 return int(re.search(r'inventory pane=\d+ equip=\d+ cursor=(\d+)',state(w)).group(1))
def flask(w,pos,inspect=False):
 if 'inventory pane=1 ' not in state(w):pack(w)
 ls=inventory_rows(w);j=[i for i,x in enumerate(ls) if 'liquid flask' in x][pos]
 if cursor(w)<25:n.step(w,'tap End;wait 0.14')
 chosen=[i for i,t in enumerate(ls) if t.startswith(' ')];d=chosen.index(j)-chosen.index(cursor(w))
 if d:n.step(w,f'rep {abs(d)} '+('Down' if d>0 else 'Up')+';wait 0.15')
 assert cursor(w)==j,(cursor(w),j)
 if inspect:
  print([t[:155] for t in n.snap(w,'flask'+str(pos)) if any(q in t.lower() for q in ('water','brine','12','measure','flask'))][-8:],flush=True)
 n.step(w,'tap Enter;wait 0.17')
 o=itemopts(w);print('flask',pos,len(o),[v for v in o if any(x in v.lower() for x in ('drink','transfer','rinse','douse'))][:14],flush=True);return o
def inspect(w):
 start(w,'sample')
 try:
  for i in (1,2,3):
   o=flask(w,i,True)
   if any('rinse acid' in s for s in o):choose(w,'rinse acid');print(capturetext(w,'inspect'+str(i))[-180:])
   n.step(w,'tap Escape;wait 0.16')
 finally:n.step(w,'quit')
if __name__=='__main__':inspect('bottles')
