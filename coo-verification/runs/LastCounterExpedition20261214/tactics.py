from ingress import *
from readfield import show
def lob(w,item,dx,dy):
 close(w);open_food(w,item);n.cmd(r/'play.py','pick',w,'Throw');route=[]
 while dx or dy:
  sx=(dx>0)-(dx<0);sy=(dy>0)-(dy<0);route.append('tap '+dirs[(sx,sy)]);dx-=sx;dy-=sy
 n.step(w,';'.join(route+['tap Enter','wait 0.2']));log(w)
def snap(w):n.step(w,'tap F5;wait 0.15');show(read(n.cur))
if __name__=='__main__':
 w='expedition-final';lob(w,'fire tonic',-2,-1);snap(w)
