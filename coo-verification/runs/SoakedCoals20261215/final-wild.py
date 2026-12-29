from dewplay import *
def cmpwild(src,identity,product):
 a=read(r/src);f=a['field_ref'];pid=a['pid']
 v=(a['metadata']['Turn'],a['cells'][pid],[(i,a['cells'].get(k))for k,(i,bp,b) in a['entries'].items() if i==identity and k in a['cells']],[(i,f(b,'StackCount') or 1,f(b,'InInventory')==pid)for k,(i,bp,b) in a['entries'].items() if bp==product])
 print(src,v,flush=True);return v
berry=('nearberries-beside','Numpad7','wild berries','bush','2116','WildBerries','1–3')
hive=('nearhive-beside','Numpad3','honeycomb','hive','2117','Honeycomb','1–2')
def trial(w,case):
 src,key,what,noun,identity,product,amount=case
 src='../DewRinse20261215/'+src
 start(w,src)
 try:
  before=cmpwild(src,identity,product)
  rows=look(w,key,'offer')
  text=capturetext(w,'initial');print('hint',text[-295:],flush=True)
  n.step(w,'tap F1;wait 0.26');f1=' '.join(n.snap(w,'F1')[:22]);print('detail',f1,flush=True)
  capture(w,'field-notes')
  assert '×'+amount in f1 and 'removes the '+noun in f1, f1
  game(w);rows=look(w,key,'again');n.pick(w,rows,'examine')
  detail=capturetext(w,'examined');print('examine',detail[:375],flush=True)
  game(w);n.archive(w,w+'-cancel');assert cmpwild(w+'-cancel',identity,product)==before
  rows=look(w,key,'fresh');n.pick(w,rows,'harvest');watch(w);game(w)
  n.archive(w,w+'-taken')
  t=cmpwild(w+'-taken',identity,product)
  assert t[0]==before[0]+10 and not t[2] and len(t[3])==1 and t[3][0][2]
  pack(w);select(w,what);print('pack',what,itemopts(w)[:11],flush=True);capture(w,'possible')
  assert '×'+amount in detail and 'removes the '+noun in detail and 'ground' in detail and '×'+amount in text
 finally:n.step(w,'quit')
def resumefood(w,base,case,pay=False):
 src,key,what,noun,identity,product,amount=case
 start(w,base)
 try:
  n.archive(w,w+'-retained')
  t=cmpwild(w+'-retained',identity,product);assert cmpwild(base,identity,product)==t and not t[2]
  here=look(w,key,'vacant');assert not any('harvest' in x for x in here)
  game(w);pack(w);select(w,what);assert 'eat' in itemopts(w)
  n.cmd(r/'play.py','pick',w,'smear sticky coating' if pay else 'eat')
  watch(w);game(w);n.archive(w,w+'-used');u=cmpwild(w+'-used',identity,product)
  assert t[0]+10==u[0] and sum(q for _,q,_ in u[3])==sum(q for _,q,_ in t[3])-1
 finally:n.step(w,'quit')
if __name__=='__main__':
 for w,c in [('field-berries',berry),('field-comb',hive)]:
  try:trial(w,c)
  except Exception:
   import traceback;traceback.print_exc()
 for w,base,c,coat in [('berries-eat','field-berries-taken',berry,False),('comb-coat','field-comb-taken',hive,True),('comb-eat','field-comb-taken',hive,False)]:
  try:resumefood(w,base,c,coat)
  except Exception:
   import traceback;traceback.print_exc()
