from vine import *
src='../CaveStairs20261215/linked-above'
def stock(name):
 a=read(r/name);f=a['field_ref'];print(name,pose(name,False),[(i,bp,f(b,'Volume'),f(b,'Charges'),b'BurningEffect'in b)for k,(i,bp,b)in a['entries'].items() if (f(b,'InInventory')==a['pid'] and bp in ('Torch','LiquidFlask'))or(k in a['cells'] and bp in ('TarSeep','OilSlick','BrinePool'))])
def inspect(w):
 rows=look(w,'D','east');capture(w,'offer')
 if 'examine' in rows:n.pick(w,rows,'examine');print('seep',capturetext(w,'seep')[:820],flush=True)
 game(w);pack(w);print('tools',inventory_rows(w)[:37],flush=True);select(w,'torch');print('torch',itemopts(w),flush=True);capture(w,'torch');game(w)
 pack(w);select(w,'liquid flask');print('flask',itemopts(w),flush=True);capture(w,'flask');game(w)
 n.archive(w,w+'-back');stock(w+'-back')
def first(w):
 start(w,src)
 try:
  n.walk(w,src,26,8,w+'-beside');watch(w);stock(w+'-beside')
  inspect(w)
 finally:n.step(w,'quit')
if __name__=='__main__':first(sys.argv[1])
