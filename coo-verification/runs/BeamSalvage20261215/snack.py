from campcheck import *
import gzip
def meal_branch(src,dest):
 # Controlled QA copy. Swap payloads of a single clay and raw meal, preserving both
 # entity tokens, owners, references and IDs. Neither of the original slots is edited.
 a=read(r/src);s=a['string'];f=a['field_ref'];raw=a['raw'];rows=a['entries']
 def payload(name,player):
  t,i,b=next((k,i,b)for k,(i,bp,b) in rows.items() if bp==name and (f(b,'InInventory')==a['pid'])==player and f(b,'StackCount')==1)
  assert b.startswith(a['mark']('Entity.Begin')+s(i)+s(name)) and raw.count(b)==1 and f(b,'Equipped')==0
  return i,b,f(b,'InInventory')
 c,clay,pc=payload('FireClay',True);m,meat,npc=payload('RawMeat',False)
 def swap(b,i,newid,before,after):
  before=s('InInventory')+struct.pack('<i',before);after=s('InInventory')+struct.pack('<i',after)
  assert b.count(before)==1
  return b[:4]+s(newid)+b[4+len(s(i)):].replace(before,after)
 new=raw.replace(clay,swap(meat,m,c,npc,pc)).replace(meat,swap(clay,c,m,pc,npc))
 assert len(new)==len(raw) and new!=raw
 slot=next((r/src).glob('*/Quick.sav.gz'));assert slot.parent.name!='d7b0103b7d1e435eb34962bece31b0bb'
 folder=r/dest/slot.parent.name;folder.mkdir(parents=True,exist_ok=False)
 (folder/slot.name).write_bytes(gzip.compress(new));shutil.copy2(slot.parent/'Quick.json',folder/'Quick.json')
 assert sample(src)==sample(dest);mealstock(dest)
def mealstock(src):
 a=read(r/src);p=a['pid'];f=a['field_ref']
 stock=[(i,bp,f(b,'StackCount')) for i,bp,b in a['entries'].values() if f(b,'InInventory')==p and bp in ('RawMeat','CookedMeat','FireClay')]
 print(src,stock);return stock
def cook(w,src):
 start(w,src)
 try:
  sample(src);before=mealstock(src);assert before[0][1:] == ('RawMeat',1)
  rows=look(w,'A','flame');capture(w,'hot')
  if any('cook' in t.lower() and len(t)>2 and t.lower().startswith('cook') for t in rows):
   n.pick(w,rows,'cook');watch(w)
   if 'input=Normal\n' not in state(w):
    more=menu(w,'meal-choices')
    if any('raw meat' in t.lower() for t in more):n.pick(w,more,'raw meat')
  else:
   game(w);pack(w);select(w,'raw meat');print('choices',itemopts(w));choose(w,'cook');capture(w,'cook');n.step(w,'tap Enter;wait 0.5')
  watch(w);game(w);st=snap(w,'after');assert mealstock(w+'-after')[0][1:]==('CookedMeat',1)
  pack(w);select(w,'cooked meat');capture(w,'supper')
 finally:n.step(w,'quit')
