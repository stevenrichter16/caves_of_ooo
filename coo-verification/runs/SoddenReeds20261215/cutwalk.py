from hollow import *
def observe(where):
 a=read(r/where);f=a['field_ref'];rows=[]
 for k,(i,bp,b) in a['entries'].items():
  if i in ['10336','10337','10338','7519'] or (bp in ('SalvagedTimber','Hatchet') and f(b,'InInventory')==a['pid']):
   parent=f(b,'InInventory')
   rows.append([i,bp,a['cells'].get(k), 'equipped' if f(b,'Equipped')==a['pid'] else 'pack' if parent==a['pid'] else a['entries'][parent][0] if parent in a['entries'] else '-',f(b,'StackCount') or 1])
 result=[a['metadata']['Turn'],a['cells'][a['pid']],sorted(rows)]
 print(where,result,flush=True);return result
def cside(w,source):
 start(w,source)
 try:
  observe(source)
  m=look(w,'D','east')
  n.pick(w,m,'chop for timber');watch(w);game(w);n.archive(w,w+'-cut');observe(w+'-cut')
  m=look(w,'D','spilled');game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':cside('ground','../LogCache20261215/trail-returned')
