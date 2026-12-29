from basket import *
origin='../NestReturn20261215/bank-around-past'
def observe(src):
 a=read(r/src);p=a['pid'];m=a['metadata']
 def flag(b,k):
  word=a['string'](k);j=b.index(word)+len(word);return b[j]
 nest=[(i,a['cells'].get(k),flag(b,'Triggered')) for k,(i,bp,b) in a['entries'].items() if bp=='PricklebrowNest' and i=='20675']
 g=sorted(i for k,(i,bp,b) in a['entries'].items() if k in a['cells'] and bp=='PrickleBrowGecko')
 result=(m['ActiveZoneID'],m['Turn'],m['HPSummary'],a['cells'][p],nest,g)
 print(src,result,flush=True);return result
def status(w):
 t=state(w);print(t.splitlines()[:2],[l[:140] for l in t.splitlines() if l.startswith('log:')][-6:],flush=True)
def check(w,tag):
 status(w);back(w);n.archive(w,w+'-'+tag);return observe(w+'-'+tag)
def shot(w,tag):
 capture(w,tag);tx=(r/w/(tag+'.labels.txt')).read_text()
 print(tag,' '.join(tx.split())[:400],flush=True);return tx
def inspect(w,d,tag):
 rows=n.cm(w,d,tag+'-options')
 print(rows[:14],flush=True)
 top=shot(w,tag+'-actions')
 if 'examine' in ' '.join(rows):
  if 'x' in rows:n.pick(w,rows,'examine')
  elif 'examine' in rows and 'nest' in rows[0]:n.step(w,'tap Enter;wait 0.32')
  else:back(w);return
  shot(w,tag)
 back(w)
def nestdir(pos):
 dx,dy=54-pos[0],19-pos[1]
 return {(1,0):'D',(-1,0):'A',(0,1):'S',(0,-1):'W',(-1,-1):'Numpad7',(-1,1):'Numpad1',(1,-1):'Numpad9',(1,1):'Numpad3',(0,0):'Period'}.get((dx,dy))
def branch(w,mode,src=origin):
 obs=observe(src);start(w,src)
 try:
  status(w)
  if mode=='manual':
   inspect(w,'A','before');n.step(w,'tap A;wait 0.34');o=check(w,'stepped')
   assert o[1]==2700 and o[3]==(54,19) and o[4][0][2]==1 and len(o[5])==16
   inspect(w,'Period','disturbed')
  elif mode=='interrupt':
   n.step(w,'tap LeftShift Comma;pad LeftShoulder;wait 0.35')
   o=check(w,'paused')
   assert o[0]==obs[0] and o[1]>obs[1] and o[4][0][2]==0 and len(o[5])==0
   dr=nestdir(o[3])
   if dr:inspect(w,dr,'bypassed')
   else:inspect(w,'Period','standing')
   o2=check(w,'still')
   assert o==o2
  elif mode=='continue':
   o=check(w,'reloaded');assert o==obs
   inspect(w,'Period','landing')
  elif mode=='resume':
   o=check(w,'reloaded');assert o==obs
   dr=nestdir(o[3])
   if dr:inspect(w,dr,'bypassed')
   n.step(w,'tap LeftShift Comma;wait 4')
   o2=check(w,'arrived')
   inspect(w,'Period','landing')
  elif mode=='return':
   n.step(w,'tap LeftShift Period;wait 4')
   o=check(w,'returned')
   inspect(w,'Period','back-here')
 finally:n.step(w,'quit')
if __name__=='__main__':branch(*args[1:])
