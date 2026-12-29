from sand import *
from peat import row
import sys
def facts(src):
 a=read(r/src);f=a['field_ref'];pid=a['pid'];pos=a['cells'][pid]
 sand=sorted((i,f(b,'StackCount') or 1) for k,(i,bp,b) in a['entries'].items() if bp=='SilverSand' and f(b,'InInventory')==pid)
 marks=sorted((i,a['cells'].get(k),b'north' in b) for k,(i,bp,b) in a['entries'].items() if bp=='TrailMark')
 loose=sorted((i,bp) for k,(i,bp,b) in a['entries'].items() if a['cells'].get(k)==(34,12) and bp=='Torch')
 result=(a['metadata']['Turn'],pos,sand,marks,loose);print(src,result,flush=True);return result
def run(w,bag):
 start(w,torch)
 try:
  before=facts(torch)
  if bag:
   menu(w);choose(w,'mark a trail');text=capturetext(w,'reason');print('reason',text[-265:]);assert 'clear, dry ground' in text
   n.step(w,'tap Enter;wait 0.27');game(w);n.archive(w,w+'-cancel');assert facts(w+'-cancel')==before
  else:
   rows=n.cm(w,'Period','blocked');print('world before',rows[:38])
   if any('mark a trail' in s for s in rows):row(w,rows,'mark a trail','ground-reason')
   game(w)
  n.step(w,'tap S;wait 0.31');print(state(w)[:174])
  if bag:
   menu(w);choose(w,'mark north');text=capturetext(w,'point');print('clear',text[-341:]);n.step(w,'tap Enter;wait 0.24')
  else:
   rows=n.cm(w,'Period','clear');print('world after',rows[:52]);row(w,rows,'mark north','point');n.pick(w,rows,'mark north')
  game(w);n.archive(w,w+'-paid');after=facts(w+'-paid')
  assert after[:3]==(7570,(34,13),[]) and len(after[3])==1 and after[3][0][1:]==((34,13),True) and after[4]==before[4]
 finally:n.step(w,'quit')
 f=w+'-fresh';start(f,w+'-paid')
 try:
  n.archive(f,w+'-kept');assert facts(w+'-kept')==after
  n.step(f,'tap S;wait 0.24');rows=n.cm(f,'W','return');print('return',rows[:29]);n.pick(f,rows,'examine')
  text=capturetext(f,'note');print('examine',text[:480]);assert 'north' in text
  game(f);rows=n.cm(f,'W','brush');n.pick(f,rows,'brush away');game(f);n.archive(f,w+'-brushed');last=facts(w+'-brushed')
  assert last[:4]==(7590,(34,14),[],[]) and last[4]==before[4]
 finally:n.step(f,'quit')
 return after
if __name__=='__main__':
 label=sys.argv[1];a=run(label+'-bag',True);b=run(label+'-ground',False);assert a==b;print('matched',a)
