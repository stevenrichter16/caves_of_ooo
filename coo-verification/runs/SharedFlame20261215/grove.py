from cutcheck import *
origin='../BeamSalvage20261215/pocket-check-beside'
def details(src):
 a=read(r/src);p=a['pid'];f=a['field_ref'];es=a['entries']
 rows=sorted((i,bp,a['cells'][k]) for k,(i,bp,b)in es.items() if a['cells'].get(k) in [(19,3),(21,3)] and bp!='Grass')
 pack=sorted((i,bp,f(b,'StackCount')or 1)for k,(i,bp,b)in es.items() if f(b,'InInventory')==p and bp in ('MendleafSprig','GoldCoin','Hatchet'))
 meta=a['metadata'];assert meta['ActiveZoneID']=='Overworld.2.6.0'
 assert [i for i,bp,c in rows if bp=='CompostRow']==['7084','7086']
 values=(meta['Turn'],a['cells'][p],meta['HPSummary'],f(a['player'],'Drams'),rows,pack)
 print(src,values,flush=True);return values
def saved(w,t):
 game(w);n.archive(w,w+'-'+t);return details(w+'-'+t)
def tryboth(w):
 start(w,origin)
 try:
  before=details(origin);assert before[:4]==(3690,(20,3),'44/44',104)
  rows=look(w,'D','choice');assert 'search the pockets' in rows
  capture(w,'search-here');n.pick(w,rows,'everything here');picker=menu(w,'layers');assert 'compost row' in picker
  n.pick(w,picker,'compost row');rows=menu(w,'beneath');assert not any('search the pockets' in x for x in rows)
  n.pick(w,rows,'examine');print(capturetext(w,'row-text')[:375]);game(w)
  rows=look(w,'A','plant');assert 'harvest' in rows;capture(w,'mendleaf')
  game(w);assert saved(w,'cancel')==before
  rows=look(w,'D','return');n.pick(w,rows,'search the pockets');watch(w);game(w)
  n.step(w,'tap F2;wait 0.29');print('receipt',capturetext(w,'search-result')[-325:],flush=True);game(w)
  after=saved(w,'searched')
  assert after[0]==3700 and after[3]-before[3] in (0,5,10,15) and after[5]==before[5]
  assert after[4]==[x for x in before[4] if x[0]!='7124']
  rows=look(w,'D','spent');assert 'search the pockets' not in rows;game(w)
  rows=look(w,'A','harvest');n.pick(w,rows,'harvest');watch(w);game(w);end=saved(w,'collected')
  assert end[0]==3710 and end[3]==after[3] and len(end[4])==2
  assert sum(u for i,b,u in end[5] if b=='MendleafSprig') in (1,2)
 finally:n.step(w,'quit')
def revisit(w,src):
 start(w,src)
 try:
  for t,d in [('west','A'),('east','D')]:
   rows=look(w,d,t);assert not any('search the pockets' in x or 'harvest' in x for x in rows);game(w)
  assert saved(w,'reloaded')==details(src)
  pack(w);print(inventory_rows(w),flush=True);select(w,'mendleaf sprig');print(itemopts(w),flush=True);capture(w,'picked-leaves')
 finally:n.step(w,'quit')
if __name__=='__main__':
 import sys
 if sys.argv[1]=='play':tryboth(sys.argv[2])
 else:revisit(sys.argv[2],sys.argv[3])
