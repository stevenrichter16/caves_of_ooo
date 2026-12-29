from holder import *
def lift(w):
 start(w,'walk-stored')
 try:
  a=look(w,'A','before')
  n.pick(w,a,'manage box');a=n.snap(w,'manage');print('MANAGE',a[:25],flush=True)
  n.pick(w,a,'take up');watch(w);game(w);n.archive(w,w+'-picked');doc(w+'-picked','2731')
  s=read(r/(w+'-picked'));assert any(i=='2731'and s['field_ref'](b,'InInventory')==s['pid'] for i,bp,b in s['entries'].values())
 finally:n.step(w,'quit')
if __name__=='__main__':lift('box');inline('held','box-picked')
