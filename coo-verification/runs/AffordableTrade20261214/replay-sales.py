from store import *
import json
def money(src):
 a=read(r/src);f=a['field_ref'];p=a['pid'];bag=a['entries'];m=next(k for k,(i,b,_) in bag.items() if i==ostrel)
 def owned(k):return sorted((i,f(b,'StackCount') or 1) for i,bp,b in bag.values() if bp=='BogSap' and f(b,'InInventory')==k)
 return dict(tick=a['metadata']['Turn'],traveler=f(a['player'],'Drams'),farmer=f(bag[m][2],'Drams'),pack=owned(p),stock=owned(m))
def shown(w,label,needle):
 rows=n.snap(w,label);assert any(needle in t for t in rows),(needle,rows[-17:]);return rows
def complete(w,src,checkpoint,mode):
 start(w,src)
 try:
  shop(w);quote(w,'bog sap')
  if mode=='limit':
   shown(w,'limit','can afford 2 of 4');n.step(w,'tap A;wait .15;tap Y;wait .15')
   rows=shown(w,'whole-refused','Sell 4 / 4');assert 'Short by 4 drams.' in rows and 'Payment unavailable' in rows
   capture(w,'choose-affordable')
   n.step(w,'tap F1;wait .18');shown(w,'detail','can afford 2 of 4');n.step(w,'tap Escape;wait .2')
   n.step(w,'tap M;wait .15');shown(w,'smaller','Sell 2 / 4');capture(w,'two-for-six')
   n.step(w,'tap Y;wait .2')
  elif mode=='single':
   n.step(w,'tap Y;wait .2')
   quote(w,'bog sap');shown(w,'one-more','Sell 1 / 3');n.step(w,'tap Y;wait .2')
  else:
   n.step(w,'tap A;wait .15');rows=shown(w,'full','Sell 4 / 4')
   assert not any('Max ' in t for t in rows)
   capture(w,'full-cash-quote');n.step(w,'tap Y;wait .2')
  rows=shown(w,'receipt','Sell from your pack');print(w,rows[-10:],flush=True)
  game(w);n.archive(w,checkpoint)
 finally:n.step(w,'quit')
 before=money(src);after=money(checkpoint);print(before,after,flush=True)
 assert before['traveler']+before['farmer']==after['traveler']+after['farmer']
 units=4 if mode=='rich' else 2
 assert sum(v for _,v in before['pack'])-sum(v for _,v in after['pack'])==units
 assert sum(v for _,v in after['stock'])-sum(v for _,v in before['stock'])==units
 assert after['traveler']-before['traveler']==3*units
 return after
if __name__=='__main__':
 outcomes={}
 for key,src,checkpoint,mode in [('limited','ostrel-eight','partial-paid','limit'),('one-at-a-time','ostrel-eight','two-singles','single'),('rich-buyer','../StoredRemedies20261214/shopper-at-sill-farmer','whole-paid','rich')]:
  if (r/checkpoint).exists():outcomes[key]=money(checkpoint);continue
  outcomes[key]=complete(key,src,checkpoint,mode)
 assert all(outcomes['limited'][k]==outcomes['one-at-a-time'][k] for k in ['traveler','farmer','pack'])
 w='reopened';start(w,'partial-paid')
 try:
  shop(w);quote(w,'bog sap');shown(w,'reopened-purse','cannot afford');game(w);n.archive(w,'partial-continued')
 finally:n.step(w,'quit')
 outcomes['continued']=money('partial-continued');assert outcomes['continued']==outcomes['limited']
 (r/'outcomes.json').write_text(json.dumps(outcomes,indent=2)+'\n');print(outcomes,flush=True)
