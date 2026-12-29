from recovery import *
source='../StoredRemedies20261214/poison-and-bag'
def bag(source):
 a=read(r/source);f=a['field_ref'];slots={i:(k,bp,b) for k,(i,bp,b) in a['entries'].items()}
 ptr,bp,body=slots['23321'];assert bp=='FieldSatchel' and f(body,'InInventory')==a['pid']
 stored=sorted((i,bp,f(b,'StackCount') or 1) for i,(k,bp,b) in slots.items() if f(b,'InInventory')==ptr)
 return (a['metadata']['Turn'],a['metadata']['HPSummary'],stored)
def effects(w):return next(l for l in state(w).splitlines() if l.startswith('effects='))
def trial(w,name,heal):
 start(w,source)
 try:
  print('before',w,bag(source),effects(w),flush=True);assert 'PoisonedByGasEffect 9' in effects(w)
  pack(w);choose_category(w,'Containers');select(w,'field satchel');n.cmd(r/'play.py','pick',w,'Expand contents');select(w,name)
  capture(w,'choice')
  lines=(r/w/'choice.labels.txt').read_text().splitlines()
  print('choice',lines[-12:],flush=True)
  assert ('Restores 2-8 HP now.' if heal else 'Clears ordinary poison and lingering gas poisoning.') in lines
  n.step(w,'tap Enter;wait 0.70');summarize(w,'spent')
  game(w);shot(w,'','world');end=effects(w);n.archive(w,w+'-end');out=bag(w+'-end')
  print('after',w,out,end,flush=True)
  assert out[0]==7170 and ('PoisonedByGasEffect' in end)==heal
  assert out[2]==([('23316','SumpsievePad',1),('23322','KnitmossPad',1)] if heal else [('23322','KnitmossPad',2)])
 finally:n.step(w,'quit')
 kept=w+'-kept';start(kept,w+'-end')
 try:
  n.archive(kept,w+'-return');print('return',w,bag(w+'-return'),effects(kept),flush=True)
  assert bag(w+'-return')==out and effects(kept)==end
 finally:n.step(kept,'quit')
if __name__=='__main__':
 trial('gas-heal','knitmoss pad',True);trial('gas-cure','sumpsieve pad',False)
