from nest import *
def trace(w):
 raw=state(w)
 print('\n'.join(t[:200] for t in raw.splitlines() if t.startswith(('input=','zone=','actor:','log:','effect','you:','status:','terrain:')))[:1550],flush=True)
def view(w,dr,name):
 rows=n.cm(w,dr,name+'-opts')
 print(rows[:18],flush=True)
 if any('examine' in s for s in rows):
  n.pick(w,rows,'examine');shot(w,name)
 game(w)
def go(w,mode,ref):
 src={'step':base,'dry':ref+'-edge','back':ref+'-entered'}[mode]
 start(w,src)
 try:
  trace(w)
  if mode=='step':
   n.walk(w,base,24,11,ref+'-edge');trace(w);info(ref+'-edge')
   view(w,'Numpad7','mire-nw')
   assert keep(w,'after-look')==info(ref+'-edge')
   n.step(w,'tap Numpad7;wait 0.3');trace(w);keep(w,'entered')
   view(w,'Period','underfoot')
  elif mode=='dry':
   n.step(w,'tap W;wait 0.3');trace(w);keep(w,'dry')
   view(w,'A','next-to-mire')
  else:
   assert keep(w,'loaded')==info(src);view(w,'Period','underfoot-again')
   n.step(w,'tap D;wait 0.3');trace(w);keep(w,'out')
  print('PASS',w,flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':go(*args[1:4])
