from chase import *
import packbed as bag
import json
def phys(j,tag,key='wait .14',shot=False):
 a=act(j,key+';wait .48;read-fire',tag,shot)
 line=(r/j/'fire.txt').read_text().strip().splitlines()[-1]
 print(j,tag,mode(a),line,brief(a)[-2:],flush=True)
 return a
def rows(j,tag='labels'):
 x=n.snap(j,tag)
 print('UI',x[:35],flush=True)
 return x
def setup(j,variant=''):
 return phys(j,'initial','rescue '+variant+';wait .30')
def context(j,where='Numpad8',pic=True):
 a=phys(j,'options','tap C;wait .2;tap '+where+';wait .4',pic)
 if pic:bag.capture(j,'rescue-menu')
 return rows(j,'context')
def backpack(j):
 bag.pack(j);print('choices',bag.inventory_rows(j),flush=True)
def save(j):
 n.archive(j,j+'-save')
def simple(w,action,variant):
 with session(w,'learn-save') as j:
  a=setup(j,variant)
  if action=='peek':
   context(j);bag.game(j);backpack(j)
   bag.select(j,'liquid flask');print(bag.itemopts(j),flush=True)
  elif action=='rain':
   z=phys(j,'after','tap Digit3;wait .52',True);rows(j,'cast')
  elif action=='pool':
   z=phys(j,'after','tap Numpad6;wait .48',True)
  elif action=='wait':
   z=phys(j,'after','tap Period;wait .52',True)
  else:raise ValueError(action)
  if mode(state(j))=='Normal':save(j)
if __name__=='__main__':simple(sys.argv[1],sys.argv[2],' '.join(sys.argv[3:]))
