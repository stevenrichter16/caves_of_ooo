from campcheck import *
import gzip
def tool_branch(src,dest):
 # Controlled QA copy. Swap payloads of a single clay and hatchet, preserving both
 # entity tokens, owners, references and IDs. Neither of the original slots is edited.
 a=read(r/src);s=a['string'];f=a['field_ref'];raw=a['raw'];rows=a['entries']
 def payload(name,player):
  t,i,b=next((k,i,b)for k,(i,bp,b) in rows.items() if bp==name and (name !='Hatchet' or i=='10179') and (f(b,'InInventory')==a['pid'])==player and f(b,'StackCount')==1)
  assert b.startswith(a['mark']('Entity.Begin')+s(i)+s(name)) and raw.count(b)==1 and f(b,'Equipped')==0
  return i,b,f(b,'InInventory')
 c,clay,pc=payload('FireClay',True);m,meat,npc=payload('Hatchet',False)
 def swap(b,i,newid,before,after):
  before=s('InInventory')+struct.pack('<i',before);after=s('InInventory')+struct.pack('<i',after)
  assert b.count(before)==1
  return b[:4]+s(newid)+b[4+len(s(i)):].replace(before,after)
 new=raw.replace(clay,swap(meat,m,c,npc,pc)).replace(meat,swap(clay,c,m,pc,npc))
 assert len(new)==len(raw) and new!=raw
 slot=next((r/src).glob('*/Quick.sav.gz'));assert slot.parent.name!='d7b0103b7d1e435eb34962bece31b0bb'
 folder=r/dest/slot.parent.name;folder.mkdir(parents=True,exist_ok=False)
 (folder/slot.name).write_bytes(gzip.compress(new));shutil.copy2(slot.parent/'Quick.json',folder/'Quick.json')
 assert sample(src)==sample(dest)
def beam(w,src):
 start(w,src)
 try:
  assert sample(src)[0:3]==(3480,'Overworld.2.6.0',(37,15))
  n.walk(w,src,28,2,w+'-beside')
  a=read(r/(w+'-beside'));p=a['pid'];f=a['field_ref']
  print('at',a['metadata']['Turn'],a['cells'][p],[(i,bp,f(b,'InInventory'))for i,bp,b in a['entries'].values() if f(b,'InInventory')==p and bp=='Hatchet'])
  print('near',[(i,bp,c)for i,c,bp in entities(a,None) if c in [(28,1),(29,2)]])
  for d,label in [('W','beam'),('D','tree')]:
   rows=look(w,d,label);capture(w,label)
   n.pick(w,rows,'examine');print(label,capturetext(w,'see-'+label)[:660]);game(w)
  pack(w);select(w,'hatchet');print(itemopts(w));capture(w,'pack-hatchet');game(w)
  snap(w,'seen')
 finally:n.step(w,'quit')
if __name__=='__main__':
 tool_branch('field-stop-arrived','beam-tool')
 beam('beam-check','beam-tool')
