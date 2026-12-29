from ferry import *
def tracked(src):
 a=read(r/src);f=a['field_ref'];pid=a['pid']
 q={i:(bp,f(b,'InInventory'),f(b,'StackCount') or 1,a['cells'].get(k)) for k,(i,bp,b) in a['entries'].items()if i in ('10323','10319','10320','10321','10322')}
 print(src,pose(src,False),pid,q,flush=True)
 return (pose(src,False),sorted(i for i,(bp,o,count,coord) in q.items()if o==pid),q)
def take(w,src,save):
 start(w,src)
 try:
  tracked(src)
  rows=look(w,'S','basket');n.pick(w,rows,'open')
  items=n.snap(w,'stash');print('inside',items[:15],flush=True)
  assert items.count('frog oil')==2
  n.step(w,'tap Enter;wait 0.3');watch(w);game(w);n.archive(w,save)
  p,held,q=tracked(save);assert len(held)==1
  pack(w);select(w,'frog oil');print('pack choices',itemopts(w),flush=True);capture(w,'pack-actions');game(w)
  for direct in ['W','D','Numpad7','A']:
   rows=look(w,direct,'near-'+direct);game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':take('check-oil','before-there','one-held')
