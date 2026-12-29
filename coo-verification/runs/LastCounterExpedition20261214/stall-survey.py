from tactics import *
from equip import *
from guarded import route
def inspect():
 w='sill-stall';start(w,'sill-shopping');a=read(n.cur);q=a['cells'][a['pid']]
 arm=entities(a,'Armorer')[0];wall=next(v for v in entities(a,'VineWall') if v[1]==(22,7))
 print('armorer',arm,'ordinary path to any adjacent cell',route(a,q,arm[1]),flush=True)
 print('wall',wall,'approach from public space',route(a,q,wall[1]),flush=True)
 d=approach(w,wall[0]);rows=n.cm(w,d,'hedge-shop-entrance');print(rows,flush=True)
 capture(w,'visible-vine-wall');close(w);n.archive(w,'sill-stall-entrance');n.step(w,'quit')
if __name__=='__main__':inspect()
