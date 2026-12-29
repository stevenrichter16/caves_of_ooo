from control import *
import sys
outside='../PackFuel20261215/b-other-spent'
mixed='../ChoirFire20261215/supplied'
def supplies(src):
 a=read(r/src);f=a['field_ref'];p=a['pid'];return sorted([(i,bp,f(b,'StackCount') or 1,f(b,'Strikes') or 0,struct.unpack('<f',struct.pack('<i',f(b,'FuelMass')or 0))[0]) for i,bp,b in a['entries'].values() if f(b,'InInventory')==p and bp in ('FlintStriker','FireMoss','RawMeat','CookedMeat','Torch')])
def preview(w,term,bearing,name):
 pack(w);select(w,term)
 options=itemopts(w);print('OPTIONS',options,flush=True);assert len([s for s in options if 'light coals' in s])==1
 choose(w,'light coals '+bearing)
 text=capturetext(w,name);print('SELECTED',text[-374:],flush=True);assert 'cooking' in text and 'standing' not in text and 'light coals '+bearing in text
def run(w,kind):
 flint=kind=='flint'
 src=outside if flint else source if kind=='moss' else mixed
 fire='2738' if flint else '15346'
 term='flint striker' if flint else 'torch' if kind=='torch' else 'fire-moss'
 bearing='east' if flint else 'north'
 start(w,src)
 try:
  before=summarize(src,fire);items=supplies(src)
  print('BEFORE',items,flush=True)
  preview(w,term,bearing,'selection');game(w);n.archive(w,w+'-cancel')
  assert summarize(w+'-cancel',fire)==before and supplies(w+'-cancel')==items
  preview(w,term,bearing,'accepted');n.step(w,'tap Enter;wait 0.44');watch(w);game(w);n.archive(w,w+'-lit')
  after=summarize(w+'-lit',fire);paid=supplies(w+'-lit');print('PAID',paid,flush=True)
  assert after[0][0]==before[0][0]+10 and after[0][1:4]==before[0][1:4] and not after[3] and after[1]==before[1]-.5 and after[2]>300
  if flint:
   assert [e for e in items if e[1]=='FlintStriker']==[('2297','FlintStriker',1,12,0.0)]
   assert paid==[(i,k,q,b-1 if k=='FlintStriker' else b,f) for i,k,q,b,f in items]
  elif kind=='torch':assert paid==items
  else:assert paid==[e for e in items if e[1]!='FireMoss']
  rows=look(w,'D' if flint else 'W','coals');capture(w,'hearth');game(w)
 finally:n.step(w,'quit')
def returned(w,src):
 start(w,src)
 try:
  n.archive(w,w+'-loaded');assert summarize(src,'15346')==summarize(w+'-loaded','15346') and supplies(src)==supplies(w+'-loaded')
  pack(w);select(w,'torch');print('HOT',itemopts(w),flush=True);assert not any('light coals' in s for s in itemopts(w));game(w)
  rows=look(w,'W','options')
  assert any('raw meat' in s.lower() and 'cook' in s.lower() for s in rows)
  row(w,rows,'cook','recipe');n.step(w,'tap Enter;wait 0.46');watch(w);game(w);n.archive(w,w+'-meal')
  a=summarize(w+'-meal','15346');goods=supplies(w+'-meal');print('MEAL',goods,flush=True)
  assert a[0][0]==3670 and a[0][3]==-18 and a[1]==19 and not a[3] and any(x[1]=='CookedMeat' for x in goods) and not any(x[1]=='RawMeat' for x in goods)
  n.step(w,'tap S;wait 0.4');game(w);n.archive(w,w+'-away');assert result(w+'-away')[2]==(28,3)
  n.step(w,'tap W;wait 0.4');game(w);n.archive(w,w+'-back');assert result(w+'-back')[2]==(28,2)
  rows=look(w,'W','again');print('RETURNED',summarize(w+'-back','15346'),flush=True);game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 if sys.argv[1]=='continued':returned(sys.argv[2],sys.argv[3])
 else:run(sys.argv[2],sys.argv[1])
