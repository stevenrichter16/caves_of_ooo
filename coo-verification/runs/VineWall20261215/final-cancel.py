from heat_proof import *
w='final-cancel'; start(w,base)
try:
 rows=look(w,'D','soaked');n.pick(w,rows,'ignite')
 n.step(w,'tap Down;wait 0.25')
 capture(w,'strike');n.step(w,'tap Escape;wait 0.27')
 game(w);n.archive(w,'final-decline')
 assert pose('final-decline')==pose(base)
 assert fr('final-decline')==fr(base)
 def inventory(src):
  a=read(r/src);f=a['field_ref']
  return [(i,bp,f(b,'StackCount'),f(b,'Strikes'),f(b,'Volume')) for i,bp,b in a['entries'].values() if f(b,'InInventory')==a['pid']]
 assert sorted(inventory('final-decline'))==sorted(inventory(base))
 assert "Uses one strike. 12 left." in (r/w/'strike.labels.txt').read_text()
 print('OK final-cancel')
finally:n.step(w,'quit')
