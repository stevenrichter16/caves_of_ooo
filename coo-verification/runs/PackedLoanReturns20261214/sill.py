from equip import buy, merchant, close
from browse import *
def at_shop():
 w='buy-a-satchel';start(w,'../RegionalToolReturns20261214/packet')
 try:
  shop=merchant(w,'52759');print('offers',shop,flush=True)
  buy(w,'field satchel','satchel');n.archive(w,'bought-satchel')
  a=read(r/'bought-satchel');f=a['field_ref'];assert any(i=='52775' and f(b,'InInventory')==a['pid'] for i,_,b in a['entries'].values())
 finally:n.step(w,'quit')
if __name__=='__main__':at_shop()
