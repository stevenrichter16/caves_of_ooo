from compare import *
source='../CondenserVesselChoice20261201/vent-ready'
def show(w,src):
 start(w,src)
 try:
  arch(w,'opening')
  for k,d in [('south','S'),('southwest','Numpad1')]:
   rows=n.cm(w,d,k);print(k,rows[:24],flush=True)
   if any('condense' in t for t in rows):
    n.pick(w,rows,'condense');print('nested',n.snap(w,k+'-choices')[:39],flush=True)
   game(w)
  pack(w);print('inventory', [v for v in inventory_rows(w) if any(key in v.lower() for key in ['garden','flask','condens','glass'])],flush=True)
  select(w,'steam condenser');print('condenser actions',itemopts(w),flush=True);print(capturetext(w,'tool')[-740:],flush=True);game(w)
  pack(w);select(w,'liquid flask');print('flask',itemopts(w)[:14],flush=True);game(w);arch(w,'back')
 finally:n.step(w,'quit')
if __name__=='__main__':show('trial',source)
