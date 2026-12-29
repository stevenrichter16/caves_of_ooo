from heat_proof import *
w='decline-fuel'; start(w,base)
try:
 rows=look(w,'D','soaked');n.pick(w,rows,'ignite')
 n.step(w,'tap Down;wait 0.25')
 capture(w,'strike');n.step(w,'tap Escape;wait 0.27')
 game(w);n.archive(w,'no-charge')
 assert pose('no-charge')==pose(base)
 assert fr('no-charge')==fr(base)
 def inventory(src):
  a=read(r/src);f=a['field_ref']
  return [(i,bp,f(b,'StackCount'),f(b,'Strikes'),f(b,'Volume')) for i,bp,b in a['entries'].values() if f(b,'InInventory')==a['pid']]
 assert sorted(inventory('no-charge'))==sorted(inventory(base))
 print('OK decline-fuel')
finally:n.step(w,'quit')
