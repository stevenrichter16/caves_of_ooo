from holder import *
import shutil,struct
import gzip
def tool_branch(src,dest):
 # Controlled QA copy. Swap payloads of a single manual and hatchet, preserving both
 # entity tokens, owners, references and IDs. Neither of the original slots is edited.
 a=read(r/src);s=a['string'];f=a['field_ref'];raw=a['raw'];rows=a['entries']
 def payload(name,player):
  t,i,b=next((k,i,b)for k,(i,bp,b) in rows.items() if bp==name and (name !='Hatchet' or i=='10179') and (f(b,'InInventory')==a['pid'])==player and f(b,'StackCount')==1)
  assert b.startswith(a['mark']('Entity.Begin')+s(i)+s(name)) and raw.count(b)==1 and f(b,'Equipped')==0
  return i,b,f(b,'InInventory')
 c,clay,pc=payload('WellMaintenanceManual',True);m,meat,npc=payload('Hatchet',False)
 def swap(b,i,newid,before,after):
  before=s('InInventory')+struct.pack('<i',before);after=s('InInventory')+struct.pack('<i',after)
  assert b.count(before)==1
  return b[:4]+s(newid)+b[4+len(s(i)):].replace(before,after)
 new=raw.replace(clay,swap(meat,m,c,npc,pc)).replace(meat,swap(clay,c,m,pc,npc))
 assert len(new)==len(raw) and new!=raw
 slot=next((r/src).glob('*/Quick.sav.gz'));assert slot.parent.name!='d7b0103b7d1e435eb34962bece31b0bb'
 folder=r/dest/slot.parent.name;folder.mkdir(parents=True,exist_ok=False)
 (folder/slot.name).write_bytes(gzip.compress(new));shutil.copy2(slot.parent/'Quick.json',folder/'Quick.json')
site='../CartHarness20261128/archives/'
cold='../BurningCartCooking20261127/archives/AtCart'
lit='../BurningCartCooking20261127/archives/LitBeforeCook'
peat='../PeatWater20261215/bank-draw'
def profile(src):
 a=read(r/src);p=a['pid'];f=a['field_ref'];x,y=a['cells'][p]
 result=(a['metadata']['Turn'],a['metadata']['ActiveZoneID'],(x,y),[(i,bp,a['cells'].get(k),f(b,'StackCount'),f(b,'InInventory'))for k,(i,bp,b) in a['entries'].items() if (bp in ('SalvagedTimber','Hatchet','CuredLeatherOffcut','RawMeat') and f(b,'InInventory')==p) or (bp in ('OverturnedCart','BoatHookPost') and k in a['cells'])])
 print(src,result,flush=True);return result
def before(w,src,d='D'):
 start(w,src)
 try:
  prior=profile(src)
  rows=look(w,d,'wreck');capture(w,'surface')
  assert not any('salvaged timber' in t for t in rows)
  n.pick(w,rows,'examine');print('READ',capturetext(w,'see')[:720],flush=True);game(w)
  pack(w);select(w,'hatchet');opts=itemopts(w);print('TOOL',opts,flush=True);capture(w,'held')
  assert not any('cart' in t or 'post' in t for t in opts)
  game(w);n.archive(w,w+'-saved');assert profile(w+'-saved')==prior
 finally:n.step(w,'quit')
if __name__=='__main__':
 for s,dest in [(site+'ColdHarness','intact'),(cold,'old-cart'),(lit,'aflame'),(site+'CharredAfterDousing','cooled')]:
  tool_branch(s,dest);profile(dest)
 before('initial','intact')
