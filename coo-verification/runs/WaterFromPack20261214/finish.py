from verify import *
def take(w,src):
 start(w,src)
 try:
  water(w);assert not any(t.startswith('water ') for t in itemopts(w))
  game(w)
  rows=n.cm(w,'D','ripe')
  n.pick(w,rows,'harvest into your pack')
  log(w);game(w);capture(w,'picked')
  n.archive(w,w+'-picked')
  a=read(r/(w+'-picked'));f=a['field_ref']
  print('crop goods',[(i,bp,f(b,'StackCount') or 1)for k,(i,bp,b) in a['entries'].items() if f(b,'InInventory')==a['pid'] and 'Sumpsieve' in bp])
  observe(w+'-picked')
  water(w);assert not any(t.startswith('water ') for t in itemopts(w));game(w)
  print('empty bed',n.cm(w,'D','unplanted'))
 finally:n.step(w,'quit')
if __name__=='__main__':take('ripe-check','field-return-ripe')
