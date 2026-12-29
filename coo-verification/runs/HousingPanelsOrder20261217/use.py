from prove import *
def panelmenu(w):
 keys=';'.join('tap '+letter.upper() for letter in 'panel')
 n.step(w,'tap I;wait .2')
 rows=n.snap(w,'current')
 if 'AVAILABLE GEAR' in rows:n.step(w,'tap Tab')
 a=step(w,'tap Slash;'+keys+';tap Enter;tap Enter;wait .28','panel-options')
 print(a[:450])
 return a
def resale(w,src):
 launch(w,src)
 rows=merchant(w,startAt=None)
 ix=index(rows,'timber wall panel',False)
 q=step(w,'tap Tab;rep %d Down;tap Enter;tap Right'%ix,'spares')
 assert 'Sell 2 / 11 · 2 drams' in q,q[-271:]
 a=step(w,'tap Y;wait .24','sold')
 show(w,'tap Escape;wait .2')
 assert 'drams=154' in state(w)
 n.archive(w,w+'-sale');finish(w)
 t=info(w+'-sale')
 assert t['actor'][0]==154 and t['merchant'][0]==667
 assert len(t['merchant'][1][P])==2 and len(t['actor'][1][P])==9
 launch(w+'-again',w+'-sale')
 n.archive(w+'-again',w+'-resave');finish(w+'-again')
 assert t==info(w+'-resave')
 print('OK resale')
if __name__=='__main__':
 w='old-order'
 launch(w,'verified-exact-continued')
 panelmenu(w)
 finish(w)
def fieldtrip(w,src):
 launch(w,src)
 t=show(w,'tap LeftShift Comma;wait .4');assert 'zone=WorldMap' in t
 t=show(w,'tap Numpad9;wait .2;tap D;wait .3;tap LeftShift Period;wait .7');assert 'zone=Overworld.12.9.0' in t
 return panelmenu(w)
