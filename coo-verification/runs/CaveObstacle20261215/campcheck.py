from fieldhaul import *
edge='../HaulRequirements20261215/brush-edge-camp'
village='../WorldWater20261214/free-cold'
def sample(src):
 a=read(r/src);f=a['field_ref'];pid=a['pid'];x,y=a['cells'][pid]
 def num(b,k):
  raw=f(b,k);return round(struct.unpack('<f',struct.pack('<i',raw))[0],3) if raw!=None else None
 at=[];stock=[]
 for k,(i,bp,b) in a['entries'].items():
  pos=a['cells'].get(k)
  if pos and max(abs(pos[0]-x),abs(pos[1]-y))<=1 and bp in ('DryBrush','FieldCampfire','Campfire','BrushKindling'):
   at.append((i,bp,pos,num(b,'FuelMass'),num(b,'Temperature'),b'Harvestable' in b))
  if f(b,'InInventory')==pid and bp in ('BrushKindling','FireMoss','SalvagedTimber','LiquidFlask'):
   stock.append((i,bp,f(b,'Volume') if bp=='LiquidFlask' else f(b,'StackCount')))
 st=a['metadata']['Turn'],a['metadata']['ActiveZoneID'],(x,y),a['metadata']['HPSummary'],sorted(at),sorted(stock)
 print(src,st,flush=True);return st
def snap(w,t):
 game(w);n.archive(w,w+'-'+t);return sample(w+'-'+t)
def menu(w,t):
 rows=n.snap(w,t);print(t,' '.join(s for s in rows if len(s)>1)[:732],flush=True);return rows
def feed(w,d,term='brush kindling'):
 rows=look(w,d,'feeding')
 if any('fuel fire' in t for t in rows):
  n.pick(w,rows,'fuel fire');rows=menu(w,'choose-fuel')
 n.pick(w,rows,term);watch(w);game(w)
def first(w):
 start(w,edge)
 try:
  before=sample(edge);rows=look(w,'Numpad9','offered')
  capture(w,'on-the-sand');n.pick(w,rows,'examine');menu(w,'examine');capture(w,'examine-brush');game(w)
  rows=look(w,'Numpad9','return');game(w);cancel=snap(w,'cancel')
  assert cancel[0]==12310 and cancel[-1]==before[-1] and cancel[4][0][-1]
  rows=look(w,'Numpad9','collect');n.pick(w,rows,'gather kindling');watch(w);game(w)
  after=snap(w,'picked')
  assert after[0]==12320 and len(after[4])==1 and after[4][0][3]==0 and after[5][0][1:]==('BrushKindling',1)
  look(w,'Numpad9','cleared');game(w)
  feed(w,'D');spent=snap(w,'fed')
  assert spent[0]==12330 and spent[-1]==[] and spent[4][0][3]==5
  look(w,'D','cold');capture(w,'unlit')
 finally:n.step(w,'quit')
def frompack(w,src):
 start(w,src)
 try:
  sample(src);pack(w);print(inventory_rows(w));select(w,'brush kindling');print('choices',itemopts(w))
  choose(w,'feed');capture(w,'from-inventory')
  game(w);assert snap(w,'cancel')==sample(src)
  pack(w);select(w,'brush kindling');choose(w,'feed');n.step(w,'tap Enter;wait 0.5');watch(w);game(w)
  assert snap(w,'fed')==sample('edge-fire-fed')
  look(w,'D','cold');capture(w,'unlit')
 finally:n.step(w,'quit')
def checkback(w,src):
 start(w,src)
 try:
  camp=look(w,'D','continue');assert 'Fuel: 5 / 30' in camp and not any('brush kindling' in t for t in camp)
  capture(w,'at-five');game(w);rows=look(w,'Numpad9','sand');assert not any('gather kindling' in t for t in rows)
  assert snap(w,'back')==sample(src)
 finally:n.step(w,'quit')
def walkin(w):
 start(w,village)
 try:
  sample(village);n.step(w,'rep 4 Numpad7;rep 2 A;wait 0.38');watch(w)
  assert snap(w,'arrived')[2]==(37,15)
  look(w,'Numpad7','found-brush');game(w);c=look(w,'A','site')
  n.pick(w,c,'build unlit campfire');watch(w);game(w)
  c=look(w,'Numpad7','patch');n.pick(w,c,'gather kindling');watch(w);game(w)
  snap(w,'ready');c=look(w,'A','choice')
  if any('fuel fire' in t for t in c):n.pick(w,c,'fuel fire');menu(w,'compare')
 finally:n.step(w,'quit')
if __name__=='__main__':
 first('edge-fire')
 frompack('edge-pack','edge-fire-picked')
 checkback('edge-return','edge-pack-fed')
 walkin('field-stop')
