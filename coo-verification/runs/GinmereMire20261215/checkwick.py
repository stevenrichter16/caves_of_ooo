from carrier import *
from peat import row
import struct
src='../PackCoals20261215/trip-torch-lit'
def saved(loc):
 a=read(r/loc);f=a['field_ref'];p=a['pid']
 def num(b,key):
  v=f(b,key);return round(struct.unpack('<f',struct.pack('<i',v))[0],4) if v is not None else None
 lights=sorted((bp,i,a['cells'].get(k),f(b,'InInventory')==p,num(b,'FuelMass'),num(b,'Temperature')) for k,(i,bp,b) in a['entries'].items() if bp in ('WickrushCandle','Torch','FieldCampfire','FireMoss') and (a['cells'].get(k) in [(27,2),(28,1)] or f(b,'InInventory')==p))
 out=(a['metadata']['Turn'],a['cells'][p],lights)
 print('SAVED',loc,out,flush=True);return out
def now(w,tag):
 game(w);n.archive(w,w+'-'+tag);return saved(w+'-'+tag)
def opts(w,tag):
 rows=n.cm(w,'A',tag+'-c');print('CANDLE',rows,flush=True);capture(w,tag);return rows
def setup():
 w='supply-wick';start(w,src)
 try:
  saved(src);n.step(w,'place-wick;wait 0.32');print((r/w/'supplied.txt').read_text())
  assert 'True' in (r/w/'supplied.txt').read_text()
  before=now(w,'start');lines=opts(w,'before')
  if any('ignite' in t for t in lines):
   n.pick(w,lines,'ignite');lines=shot(w,'ignite')
  print('CHOICES',lines,flush=True)
  if any('light wickrush candle at nearby' in t for t in lines):
   n.pick(w,lines,'light wickrush candle at nearby');watch(w);now(w,'burning')
   lines=opts(w,'burning');n.pick(w,lines,'extinguish');watch(w);now(w,'out')
  elif any('extinguish' in t for t in lines):
   n.pick(w,lines,'extinguish');watch(w);now(w,'out')
 finally:n.step(w,'quit')
if __name__=='__main__':setup()
