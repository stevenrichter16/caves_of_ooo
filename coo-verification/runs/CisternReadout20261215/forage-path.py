from dewplay import *
def trip(w,src,target):
 start(w,src)
 try:
  d=approach(w,target);watch(w);print('dir',d,flush=True)
  n.archive(w,w+'-beside')
  rows=look(w,d,'near');print(rows[:14],flush=True)
  n.pick(w,rows,'examine');print('info',n.snap(w,'examined')[:19],flush=True)
  game(w);rows=look(w,d,'back');n.pick(w,rows,'harvest');watch(w);game(w)
  n.archive(w,w+'-took')
  a=read(r/(w+'-took'))
  print('loot',[(i,bp,a['cells'].get(k),a['field_ref'](b,'InInventory'),a['field_ref'](b,'StackCount'))for k,(i,bp,b) in a['entries'].items() if bp in ['Honeycomb','WildBerries'] or i==target],flush=True)
  print('after',look(w,d,'after')[:14],flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':
 for w,item in [('nearberries','2116'),('nearhive','2117')]:
  try:trip(w,'../PackFuel20261215/b-timber-back',item)
  except Exception:
   import traceback;traceback.print_exc()
