from bench import *
def trial(w,src,store):
 begin_tool(w,src)
 full=src=='bench-full'
 name='boxed' if store else 'carried'
 check=(r/w/'pantry.txt').read_text().splitlines()[-1]
 assert ('weight=19/19 ' if full else 'weight=19/150 ') in check
 if full:
  capture(w,'both')
  blocked=show(w,'blocked','tap Right')
  assert any('2 lb' in t for t in blocked),blocked
  capture(w,'weight')
  n.step(w,'pad East;wait .28;pantry')
  assert 'tick=4300' in oset(w) and (r/w/'pantry.txt').read_text().splitlines()[-1]==check
  choices=n.cm(w,'A','reopen')
  idx=choices.index("make steam condenser")
  steps=sum(1 for x in choices[:idx] if len(x)==1)-1
  ready=show(w,'ready',f'rep {steps} Down')
  assert any('Leave the finished tool' in t for t in ready)
  finish(w,'pad South;wait .32',True,w+'-save')
 else:
  capture(w,'depart')
  if store:
   rows=show(w,'to-box','tap Right')
   assert any('Leave the finished tool' in t for t in rows)
   capture(w,'leave')
  finish(w,'tap Enter;wait .34',store,w+'-save')
def loaded(w,src):
 start(w,src)
 rows=show(w,'contents','tap C;tap A;wait .25;tap O;wait .32')
 assert any('steam condenser' in l for l in rows),rows
 t=(r/w/'pantry.txt').read_text().splitlines()[-1]
 source=(r/src.replace('-save','')/'pantry.txt').read_text().splitlines()[-1]
 print('saved',source,'reloaded',t)
 assert t==source
 capture(w,'stored')
 n.step(w,'tap Escape;wait .3;quit')
if __name__=='__main__':
 trial('limit','bench-full',True)
 loaded('revisit','limit-save')
 trial('departure','bench-stock',False)
 trial('return','bench-stock',True)
