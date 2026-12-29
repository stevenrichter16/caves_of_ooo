from spill import *
def info(src):
 a=read(r/src);f=a['field_ref']
 held={i:(f(b,'Volume')or 0)for k,(i,bp,b)in a['entries'].items()if bp=='LiquidFlask'and f(b,'InInventory')==a['pid']}
 world=[(i,a['cells'][k],f(b,'Volume'))for k,(i,bp,b)in a['entries'].items() if bp=='PouredLiquidPool' and a['cells'].get(k) in [(48,5),(46,6)]]
 out=(a['metadata']['Turn'],a['metadata']['ActiveZoneID'],a['cells'][a['pid']],a['metadata']['HPSummary'],sorted(held.items()),sorted(world))
 print(src,out,flush=True);return out
def mark(w,s):
 game(w);n.archive(w,s);return info(s)
def readit(w,d,liquid,units):
 rows=look(w,d,'ground')
 cue=(f'1 measure of {liquid} remains.' if units==1 else f'{units} measures of {liquid} remain.')
 assert ' '.join(rows).count(cue)==1,rows
 capture(w,'supply')
 n.pick(w,rows,'examine');text=capturetext(w,'examine');print('examine',text[:411]);assert text.count(cue)==1,text
 if d=='Numpad9':assert 'steam cloud' in text
 game(w)
def recover(w,src,d,bag):
 start(w,src)
 try:
  old=info(src);assert old[0]==2630 and old[-1][0][-1]==1
  readit(w,d,'water',1)
  if bag:
   flask(w);choose(w,'fill with water');print('flask',capturetext(w,'refill')[-530:])
  else:
   rows=look(w,d,'recheck');n.pick(w,rows,'fill a vessel');print('fill',capturetext(w,'refill')[-480:])
  game(w);assert mark(w,w+'-cancel')==old
  if bag:
   flask(w);choose(w,'fill with water')
  else:
   rows=look(w,d,'again');n.pick(w,rows,'fill a vessel')
  n.step(w,'tap Enter;wait 0.5');watch(w);after=mark(w,w+'-after')
  assert after[0]==2640 and after[1:4]==old[1:4] and not after[-1]
  expected=dict(old[4]);expected['2233'if bag else '2232']+=1;assert after[4]==sorted(expected.items())
  rows=look(w,d,'drawn');assert '1 measure of water' not in ' '.join(rows)
 finally:n.step(w,'quit')
def returntrip(w,src,d):
 start(w,src)
 try:
  old=info(src);rows=look(w,d,'after-reload');capture(w,'drained')
  assert not old[-1] and not any('fill a vessel' in row or 'measure of water remains' in row for row in rows)
  game(w);flask(w);assert not any('fill with water' in row for row in itemopts(w))
  capture(w,'returned-flask');assert mark(w,w+'-verified')==old
 finally:n.step(w,'quit')
def brine(w):
 start(w,spent)
 try:
  old=info(spent);flask(w,3);choose(w,'pour brine west');capture(w,'pour-brine');n.step(w,'tap Enter;wait 0.55');watch(w);after=mark(w,w+'-after')
  assert after[0]==2630 and after[-1][0][-1]==4 and dict(after[4])['2235']==0
  readit(w,'A','brine',4)
 finally:n.step(w,'quit')
def saltreturn(w,src):
 start(w,src)
 try:
  readit(w,'A','brine',4);rows=look(w,'A','beforefill')
  n.pick(w,rows,'fill a vessel');print('draw',capturetext(w,'brine-draw'));n.step(w,'tap Enter;wait 0.5');watch(w);after=mark(w,w+'-refilled');assert not after[-1] and dict(after[4])['2232']==4
 finally:n.step(w,'quit')
if __name__=='__main__':
 t=sys.argv[1]
 for case in sys.argv[2:]:
  if case=='hot':recover(t+'-ash',hot,'Numpad9',True)
  if case=='cool':recover(t+'-grass',cool,'A',False)
  if case=='return':returntrip(t+'-back',t+'-ash-after','Numpad9')
  if case=='brine':brine(t+'-brine')
  if case=='salt':saltreturn(t+'-salt',t+'-brine-after')
