from wet import *
rain='../CatchRain20261215/showers-rain'
def check(loc):
 a=read(r/loc);f=a['field_ref'];p=a['pid']
 def qty(b):
  i=b.find(a['string']('Moisture'))
  return round(struct.unpack_from('<f',b,i+len(a['string']('Moisture'))+1)[0],4) if i>=0 else None
 rows=[(i,bp, f(b,'StackCount') or 1,'pack' if f(b,'InInventory')==p else a['cells'].get(t),b'WetEffect' in b) for t,(i,bp,b) in a['entries'].items() if bp in ('RainClaySpoil','DryClaySpoil','HandSieve','CoarseGrit','FireClay','CampAwning','SariSnake') and (f(b,'InInventory')==p or a['cells'].get(t) and 53<=a['cells'][t][0]<=66 and 6<=a['cells'][t][1]<=16)]
 x=(a['metadata']['Turn'],a['metadata']['HPSummary'],a['cells'][p],rows);print(loc,x,flush=True);return x
def arch(w,label):
 n.archive(w,w+'-'+label);return check(w+'-'+label)
def watch(w):
 print(' '.join([s for s in state(w).splitlines() if s.startswith(('input=','zone=','log:'))][-8:])[-498:],flush=True)
def scout(w,src=rain):
 start(w,src)
 try:
  check(src)
  for j,key in enumerate(['S','Numpad3','S','Numpad3']):
   n.step(w,'tap '+key+';wait 0.3');watch(w)
   v=arch(w,str(j))
   if not any(bp=='SariSnake' for _,bp,*_ in v[3]) or int(v[1].split('/')[0])<7:break
 finally:n.step(w,'quit')
if __name__=='__main__':scout('scout')
