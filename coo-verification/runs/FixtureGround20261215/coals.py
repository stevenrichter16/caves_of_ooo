from basketplay import *
from top import stock
source='../BeamSalvage20261215/next-visit-revisited'
def result(src):
 a=read(r/src);raw=a['raw'];f=a['field_ref']
 v,=[a['int_at'](s.end()) for s in re.finditer(a['string']('RotChoir'),raw) if -200<=a['int_at'](s.end())<=200 and raw[s.end()+4:].startswith(a['string']('Palimpsest'))]
 items=[(i,bp,f(b,'StackCount') or 1) for i,bp,b in a['entries'].values() if f(b,'InInventory')==a['pid'] and bp=='FireMoss']
 z=(a['metadata']['Turn'],a['metadata']['ActiveZoneID'],a['cells'][a['pid']],v,items)
 print(src,z,flush=True);stock(src);return z
def test(w,option):
 start(w,source)
 try:
  z=result(source);assert z[:4]==(3650,'Overworld.2.6.0',(28,2),-18)
  rows=look(w,'W','hearth'); assert any(option in x.lower()for x in rows)
  row(w,rows,option,'preview');game(w);n.archive(w,w+'-back');assert result(w+'-back')==z
  rows=look(w,'W','again');n.pick(w,rows,option);watch(w)
  if 'input=Normal\n' not in state(w):print('second menu',capturetext(w,'second')[-510:])
  game(w);n.archive(w,w+'-after');result(w+'-after');look(w,'W','return');game(w)
 finally:n.step(w,'quit')
if __name__=='__main__': test(sys.argv[1],sys.argv[2])
