from tar import *
import struct
def costs(src):
 a=read(r/src);f=a['field_ref']
 def num(b,key):
  x=f(b,key);return round(struct.unpack('<f',struct.pack('<i',x))[0],4)if x is not None else None
 print(src,pose(src,False),[(i,bp,f(b,'Volume'),num(b,'FuelMass'),num(b,'Temperature'),b'BurningEffect'in b) for k,(i,bp,b) in a['entries'].items() if (f(b,'InInventory')==a['pid'] and bp=='Torch')or i in ['64927','64926']])
def trial(w,where,subject):
 start(w,'walk-tar-beside')
 try:
  if where=='c':
   rows=look(w,'D','east');capture(w,'choices')
   n.pick(w,rows,'light the surface' if subject=='film' else 'set tar seep ablaze')
  else:
   pack(w);select(w,'torch');print('actions',itemopts(w),flush=True)
   choose(w,'light the surface east' if subject=='film' else 'set tar seep ablaze')
   capture(w,'pick');n.step(w,'tap Enter;wait 0.37')
  watch(w);game(w);n.archive(w,w+'-after');costs('walk-tar-beside');costs(w+'-after')
  rows=look(w,'D','after');capture(w,'aftermenu')
 finally:n.step(w,'quit')
if __name__=='__main__':trial(*sys.argv[1:])
