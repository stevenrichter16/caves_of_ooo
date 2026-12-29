from saltfield import *
import struct
src='../CampGarden20261213/overflow-kept'
torchId='5af19e50c1904d1bae18f0978a67e61a'
def facts(src):
 a=read(r/src);f=a['field_ref'];pid=a['pid']
 def q(b,key):
  v=f(b,key);return round(struct.unpack('<f',struct.pack('<i',v))[0],5) if v is not None else None
 k,b=next((k,b) for k,(i,bp,b) in a['entries'].items() if i==torchId)
 d=(a['metadata']['Turn'],q(b,'FuelMass'),f(b,'InInventory')==pid,f(b,'Equipped')==pid,a['cells'][pid],a['cells'].get(k),a['metadata']['HPSummary'],a['metadata']['ActiveZoneID'],q(b,'Temperature'))
 print('receipt',src,d,flush=True);return d
def save(w,tag):
 game(w);n.archive(w,w+'-'+tag);return facts(w+'-'+tag)
def show(w,tag):
 capture(w,tag);print(tag,(r/w/(tag+'.labels.txt')).read_text()[:810],flush=True)
def get(w):
 rows=n.cm(w,'Period','underfoot');print('ground',rows[:16]);n.pick(w,rows,'take');watch(w);game(w)
def check(w):
 start(w,src)
 try:
  facts(src);rows=n.cm(w,'Period','fire');n.pick(w,rows,'examine');show(w,'ground');game(w)
  n.step(w,'tap Period;wait 0.33');save(w,'wait');get(w);save(w,'got')
  pack(w);print('torches',[t for t in inventory_rows(w) if 'torch' in t.lower()]);select(w,'torch');print(itemopts(w));choose(w,'examine');n.step(w,'tap Enter;wait 0.3');show(w,'packed');game(w)
  n.step(w,'tap Period;wait 0.32');save(w,'stowed')
  pack(w);select(w,'torch');choose(w,'equip');n.step(w,'tap Enter;wait 0.35');show(w,'hold');watch(w)
 finally:n.step(w,'quit')
if __name__=='__main__':check(sys.argv[1])
