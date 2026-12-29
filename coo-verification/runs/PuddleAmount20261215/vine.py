from dryfuel import *
bank='../PeatWater20261215/bank-draw'
def check(src):
 a=read(r/src);f=a['field_ref']
 loc=[(i,bp,a['cells'][k],f(b,'HP'),b'BurningEffect'in b)for k,(i,bp,b)in a['entries'].items()if k in a['cells'] and (a['cells'][k]==(58,17) or i in ['10296','10301','10307'])]
 held=[(i,bp,f(b,'StackCount')or 1)for i,bp,b in a['entries'].values()if f(b,'InInventory')==a['pid'] and bp in ('Hatchet','FireMoss','SalvagedTimber','KnotflaxCord','PlantFiber')]
 info=(pose(src,False),loc,held);print(src,info,flush=True);return info
def first(w):
 start(w,bank)
 try:
  check(bank)
  n.walk(w,bank,57,17,w+'-beside');watch(w);check(w+'-beside')
  rows=look(w,'D','east');capture(w,'before')
  if 'examine' in rows:n.pick(w,rows,'examine');print('inspect',capturetext(w,'wall')[:610])
  game(w);pack(w);select(w,'hatchet');print('tool',itemopts(w));capture(w,'tool');game(w)
  rows=look(w,'D','attempt')
  if 'break' in rows:
   n.pick(w,rows,'break');watch(w);game(w);n.archive(w,w+'-blow');check(w+'-blow')
 finally:n.step(w,'quit')
if __name__=='__main__':first(sys.argv[1])
