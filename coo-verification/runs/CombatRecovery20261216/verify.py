from recovery import *
def healing(w):
 start(w,src)
 try:
  initial=proof(src);assert 'BleedingEffect' in state(w)
  for check in ('preview','drink'):
   pack(w);select(w,'healing tonic');choose(w,'drink')
   if check=='preview':
    capture(w,check)
    rows=(r/w/'preview.labels.txt').read_text().splitlines()
    print('drink',rows[-10:],flush=True);assert any("Restores 8-26 HP now. Won't stop bleeding." in l for l in rows)
    game(w);n.archive(w,w+'-cancel');assert proof(w+'-cancel')==initial
   else:n.step(w,'tap Enter;wait 0.78')
  summarize(w,'after-drink');capture(w,'menu-after')
  cursor=int(re.search(r'inventory pane=\d+ equip=\d+ cursor=(\d+)',state(w)).group(1))
  assert 'healing tonic' in inventory_rows(w)[cursor]
  print('retained',inventory_rows(w)[cursor],flush=True)
  game(w);shot(w,'','aftermath');summarize(w,'paid');n.archive(w,w+'-used')
  out=proof(w+'-used');assert out[1]==3620
  assert [(b,n) for _,b,n,_ in out[5] if b in ('HealingTonic','TonicFlask')]==[('HealingTonic',1),('TonicFlask',1)] or sorted((b,n) for _,b,n,_ in out[5] if b in ('HealingTonic','TonicFlask'))==[('HealingTonic',1),('TonicFlask',1)]
 finally:n.step(w,'quit')
 reload(w+'-again',w+'-used')
def pad(w):
 source='../WellmeetKeeper20261214/pads-in-satchel'
 def receipt(src):
  a=read(r/src);f=a['field_ref'];e=a['entries'];bag=next(k for k,(i,bp,b) in e.items() if i=='78577' and bp=='FieldSatchel' and f(b,'InInventory')==a['pid'])
  stack=next(b for i,bp,b in e.values() if i=='78578' and bp=='KnitmossPad' and f(b,'InInventory')==bag)
  return (a['metadata']['Turn'],a['metadata']['HPSummary'],f(stack,'StackCount'),sorted(i for i,bp,b in e.values() if bp=='TonicFlask' and f(b,'InInventory')==a['pid']))
 before=receipt(source)
 start(w,source)
 try:
  pack(w);select(w,'field satchel');n.cmd(r/'play.py','pick',w,'Expand contents')
  n.step(w,'tap Down;tap Enter;wait 0.3');capture(w,'apply')
  rows=(r/w/'apply.labels.txt').read_text().splitlines();print('pad',rows[-12:],flush=True)
  assert any('Restores 2-8 HP now.' in line for line in rows)
  n.step(w,'tap Enter;wait 0.75');summarize(w,'after-pad')
  assert 'input=InventoryOpen' in state(w);game(w);n.archive(w,w+'-paid')
  after=receipt(w+'-paid');print('stored',before,after,flush=True);assert after[0]==before[0]+10 and 13<=int(after[1].split('/')[0])<=19 and after[2]==1 and before[3]==after[3]
 finally:n.step(w,'quit')
 w2=w+'-fresh';start(w2,w+'-paid')
 try:
  n.archive(w2,w+'-restored');assert receipt(w+'-restored')==after;print('pad fresh Continue',after,flush=True)
 finally:n.step(w2,'quit')
if __name__=='__main__':
 healing('battle');pad('satchel')
