from browse import *
def meal(src):
 a=read(r/src);f=a['field_ref'];p=a['pid']
 return {'tick':a['metadata']['Turn'],'hp':a['metadata']['HPSummary'],'at':a['cells'][p],
 'carried_meat':[(i,f(b,'StackCount') or 1) for i,bp,b in a['entries'].values() if bp=='DriedMeat' and f(b,'InInventory')==p],
 'floor_meat':[(i,f(b,'StackCount') or 1,a['cells'][k]) for k,(i,bp,b) in a['entries'].items() if k in a['cells'] and i=='2707'],'pack':sorted((i,f(b,'StackCount') or 1) for i,bp,b in a['entries'].values() if f(b,'InInventory')==p)}
def stable(w,d):
 n.archive(w,d);s=meal(d);print(d,{k:v for k,v in s.items() if k!='pack'},flush=True);return s
def menu(w):
 d=approach(w,'2707');q=n.cm(w,d,'initial')
 if q[0].lower().startswith('a pile') or 'dried meat' not in q[0].lower():
  n.pick(w,q,'everything here');q=n.snap(w,'all-objects');n.pick(w,q,'dried meat');q=n.snap(w,'dried-meat')
 return q
def run(w,src,frompack=False):
 b=meal(src);print('before',w,{k:v for k,v in b.items() if k!='pack'},flush=True)
 start(w,src)
 try:
  if frompack:
   pack(w);select(w,'dried meat');n.cmd(r/'play.py','pick',w,'eat')
  else:
   q=menu(w);print('offered',q,flush=True);capture(w,'meal-menu')
   n.pick(w,q,'eat one here')
  game(w);s=stable(w,w+'-after');capture(w,'after-eating')
  assert s['tick']==b['tick']+10 and s['at']==b['at'] and int(s['hp'].split('/')[0])>=int(b['hp'].split('/')[0])+1
  if frompack:
   assert len(s['carried_meat'])+1==len(b['carried_meat']) and b['floor_meat']==s['floor_meat']
  else:
   assert b['pack']==s['pack'] and sum(count for _,count,_ in s['floor_meat'])+1==sum(count for _,count,_ in b['floor_meat'])
 finally:n.step(w,'quit')
 w2=w+'-reload';start(w2,w+'-after')
 try:assert meal(w+'-after')==stable(w2,w+'-continued')
 finally:n.step(w2,'quit')
if __name__=='__main__':
 for name in sys.argv[1:] or ['floor','pack','pair']:
  run(name,'../TakeOne20261214/'+('whole-fits' if name=='pair' else 'world-one-saved'),name=='pack')
