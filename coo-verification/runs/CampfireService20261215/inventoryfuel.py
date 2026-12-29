from paidfire import *
south='../VentCamp20261215/fire-restored-lit'
north='../VentCamp20261215/lamp-before-built'
def peek(w,z):
 pack(w);listed=inventory_rows(w);print('matching', [s.strip() for s in listed if any(word in s.lower() for word in z)][:11],flush=True);game(w)
def old():
 w='earlier';start(w,north)
 try:
  peek(w,['oil','timber','tonic flask']);check=('lamp oil','tonic flask','salvaged timber')
  for item in check:
   pack(w)
   if any(x.strip().lower().startswith(item) for x in inventory_rows(w)):
    select(w,item);print(item,itemopts(w),flush=True);capture(w,'old-'+item.replace(' ','-'))
   game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':old()
