from operation import *
source='../PackFuel20261215/b-other-spent'
def lights(src):
 a=read(r/src);f=a['field_ref'];p=a['pid'];print('LIGHT',src,a['metadata']['Turn'],a['cells'][p],[(i,bp,a['cells'].get(k),f(b,'StackCount')or 1, __import__('struct').unpack('<f',__import__('struct').pack('<i',f(b,'FuelMass') or 0))[0])for k,(i,bp,b)in a['entries'].items() if bp in ('Torch','FieldCampfire','FireMoss')and(f(b,'InInventory')==p or k in a['cells'])][:8],flush=True)
def visit(w,src):
 start(w,src)
 try:
  lights(src);rows=look(w,'D','camp')
  if any('ignite >>' in v for v in rows):
   n.pick(w,rows,'ignite >>');print('FIRE',n.snap(w,'ignition')[:21],flush=True)
  game(w);pack(w);select(w,'torch');print('TORCH',itemopts(w),flush=True);game(w);n.archive(w,w+'-back');lights(w+'-back')
 finally:n.step(w,'quit')
if __name__=='__main__':visit('paired',source)
