from operation import *
def statecheck(src):
 a=read(r/src);f=a['field_ref'];p=a['pid']
 stock=[(i,bp,*(f(b,v) for v in ('SetTick','LastTick','Progress','Held','Available','Capacity','StackCount','Temperature','FuelMass'))) for k,(i,bp,b) in a['entries'].items() if i in ('2105','2106','2134','2135','2738') or (bp=='VentScale' and f(b,'InInventory')==p)]
 print('STOCK',src,a['metadata']['Turn'],stock,flush=True)
 return stock
def back(w,src):
 start(w,src)
 try:
  rows=look(w,'Numpad9','after');assert not any('gather the vent scale (' in x for x in rows);game(w)
  rows=look(w,'D','camp');assert 'ignite >>' in rows and not any('set down east' in x for x in rows);game(w)
  n.archive(w,w+'-after');check(w+'-after',(16,14));assert statecheck(src)==statecheck(w+'-after')
 finally:n.step(w,'quit')
if __name__=='__main__':
 for s in ('from-world-ready','harvest-spent'):statecheck(s)
 back('final-return','harvest-spent')
