from hollow import *
earned='../SoddenReeds20261215/visit-fresh-pack'
def observe(name):
 a=read(r/name);p=a['pid'];b=a['entries'][p][2];f=a['field_ref']
 s=(a['metadata']['Turn'],a['cells'][p],a['metadata']['HPSummary'],{k:b.find(k.encode())>=0 for k in ('RootedEffect','AcidicEffect','WetEffect')},[(i,c) for i,c,bp in entities(a,'Greatdew')])
 print(name,s,flush=True);return s
def store(w,tag):
 n.archive(w,w+'-'+tag);return observe(w+'-'+tag)
def approachDew(w):
 start(w,earned)
 try:
  m=n.cmd(r/'walk.py',r/earned,'58','16').strip()
  print('walk',m,flush=True);n.step(w,m+';wait 0.35');watch(w)
  assert store(w,'bank')[1]==(58,16)
  capture(w,'bank')
  z=look(w,'D','east')
  n.pick(w,z,'examine');print('before',n.snap(w,'read')[:36],flush=True);capture(w,'plants');game(w)
  n.step(w,'tap D;wait 0.29');watch(w);store(w,'step')
  capture(w,'landed')
 finally:n.step(w,'quit')
if __name__=='__main__':approachDew('house')
