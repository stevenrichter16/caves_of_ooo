from browse import *

def summary(src):
 a=read(r/src); f=a['field_ref']; e=a['entries']; p=a['pid']
 loops=[(i,list(a['cells'][k]),e.get(f(b,'PaidCord'),(None,))[0]) for k,(i,bp,b) in e.items() if bp=='KnotflaxSnare' and k in a['cells']]
 return {'tick':a['metadata']['Turn'],'at':list(a['cells'][p]),'cords':sorted((i,f(b,'StackCount') or 1) for i,bp,b in e.values() if bp=='KnotflaxCord' and f(b,'InInventory')==p),'loops':loops,'hp':a['metadata']['HPSummary'],'root':b'RootedEffect' in a['player']}
def save(w,name):
 n.archive(w,name);s=summary(name);print(name,s,flush=True);return s
def same(src,other):
 assert summary(src)==summary(other),(summary(src),summary(other))
def pickup(w,wrd):
 q=n.cm(w,'D','loop-menu');print('menu',q,flush=True);assert any(wrd in x.lower() for x in q)
 capture(w,'loop-menu-proof');n.pick(w,q,wrd);game(w)
def lay():
 w='lay';start(w,'../../ReadingKnotflaxCord20261214/after-inspected')
 try:
  pack(w);select(w,'knotflax cord');n.cmd(r/'play.py','pick',w,'lay cord snare east');game(w);s=save(w,'new-armed')
  assert s['cords']==[('9282',1)] and len(s['loops'])==1 and s['loops'][0][2] and s['loops'][0][2]!='9282' and s['tick']==2100
 finally:n.step(w,'quit')
def lift():
 w='lift';start(w,'new-armed')
 try:
  save(w,'armed-continued');same('armed-continued','new-armed');pickup(w,'unstake snare');s=save(w,'lifted')
  assert s['cords']==[('9282',2)] and not s['loops'] and s['at']==[65,10] and s['tick']==2110
  n.step(w,'tap D;wait 0.25');s=save(w,'walked-clear');assert s['at']==[66,10] and not s['root']
 finally:n.step(w,'quit')
def spring():
 w='step-instead';start(w,'new-armed')
 try:
  n.step(w,'tap D;wait 0.25');s=save(w,'sprung');assert not s['loops'] and s['root'] and s['cords']==[('9282',1)]
  capture(w,'sprung-loop')
 finally:n.step(w,'quit')
def old():
 w='legacy-loop';start(w,'../../ReadingKnotflaxCord20261214/snare-continued')
 try:
  pickup(w,'clear snare');s=save(w,'cleared-old');assert s['cords']==[('9282',1)] and not s['loops'] and s['tick']==2110
 finally:n.step(w,'quit')
def returns():
 for src in ['walked-clear','sprung','cleared-old']:
  w=src+'-return';start(w,src)
  try:save(w,src+'-continued');same(src,src+'-continued')
  finally:n.step(w,'quit')
if __name__=='__main__':
 for f in sys.argv[1:] or ['lay','lift','spring','old','returns']:globals()[f]()
