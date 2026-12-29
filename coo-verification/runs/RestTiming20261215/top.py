from fires import *
def stock(src):
 import struct
 a=read(r/src);f=a['field_ref'];x=a['metadata']['Turn'];m=[]
 for t,(i,bp,b) in a['entries'].items():
  if bp=='FieldCampfire' and t in a['cells']:
   m.append((i,bp,a['cells'][t],*(struct.unpack('<f',struct.pack('<i',f(b,k)))[0] for k in ('FuelMass','Temperature'))))
  if f(b,'InInventory')==a['pid'] and bp in ('SalvagedTimber','PitchpodResin','FlintStriker','Torch'):m.append((i,bp,f(b,'StackCount') or 1,f(b,'Strikes')))
 print(src,x,m,flush=True);return (x,m)
def top(w,src,d,where='c'):
 start(w,src)
 try:
  stock(src)
  rows=look(w,d,'hot');n.pick(w,rows,'fuel fire');a=menu(w,'options');capture(w,'at-fire')
  if where=='c':use(w,a,'timber')
  else:raise RuntimeError('pending')
  game(w);n.archive(w,w+'-fed');stock(w+'-fed');look(w,d,'after');capture(w,'after-fire');game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':top('before','south-hot','S')
