from browse import *
def food(src):
 a=read(r/src); f=a['field_ref']; p=a['pid']; e=a['entries']
 def where(k,b):
  o=f(b,'InInventory') or 0
  return [f(b,'StackCount') or 1,'pack' if o==p else e[o][0] if o in e else a['cells'].get(k)]
 return {i:where(k,b) for k,(i,bp,b) in e.items() if bp=='DriedMeat' and (i=='2707' or f(b,'InInventory')==p)}
def crate(w):
 d=approach(w,'18295');q=n.cm(w,d,'target')
 if not any(v.lower().startswith('open') for v in q):
  n.pick(w,q,'everything here');q=n.snap(w,'objects');n.pick(w,q,'crate');q=n.snap(w,'crate')
 n.pick(w,q,'open')
def inspect(w,single=False):
 q=n.snap(w,'picker');print('picker',q,flush=True)
 assert any('1 lb over' in x for x in q) and any('Take one' in x for x in q)!=single,q
 n.step(w,'tap F1;wait .20');rows=n.snap(w,'info');txt=' '.join(rows)
 print('details',txt,flush=True)
 assert '23/22 lb (1 lb over hard capacity)' in txt and 'You can carry this item' not in txt,txt
 assert ('Pack with this item:' if single else 'Pack with all 2:') in txt
 assert ('Take one: your pack would weigh 21/22 lb.' in txt)!=single,txt
 assert 'Lift Strength: 2' in txt
 capture(w,'pack-limit');n.step(w,'tap Escape;wait .18')
for w,src in [('crate','../AffordableTrade20261214/space-for-one-in-crate'),('floor','../AffordableTrade20261214/space-for-one'),('remaining','crate-saved')]:
 start(w,src)
 try:
  if w=='floor':n.step(w,'tap G;wait .20;tap Down;wait .15')
  else:crate(w)
  inspect(w,w=='remaining')
  if w!='remaining':n.step(w,'tap Digit1;wait .22')
  else:game(w)
  n.archive(w,w+'-saved');before=food(src);after=food(w+'-saved');b=read(r/src)['metadata']['Turn'];c=read(r/(w+'-saved'))['metadata']['Turn']
  print(w,b,c,before,after,flush=True)
  if w=='remaining':assert before==after and b==c
  else:
   assert c==b+10 and after['2707']==[1,before['2707'][1]] and any(t==[1,'pack'] for t in after.values())
 finally:n.step(w,'quit')
