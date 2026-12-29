from inventoryfuel import *
def second(w,src):
 start(w,src)
 try:
  orig=stock(src)
  rows=look(w,'D','clear')
  assert any('build unlit' in a for a in rows)
  use(w,rows,'build unlit');game(w);n.archive(w,w+'-second');prev=stock(w+'-second')
  pack(w);inventory=inventory_rows(w)
  supplies=[v for v in inventory if 'salvaged timber' in v]
  print('timber stacks',supplies,flush=True)
  assert len(supplies)>=1
  select(w,supplies[-1].strip().lower().split('  ')[0])
  print(itemopts(w),flush=True)
  offers=[o for o in itemopts(w) if 'feed ' in o.lower()]
  assert len(offers)==2
  choose(w,next(o for o in offers if 'east' in o.lower()))
  print(capturetext(w,'both')[-610:],flush=True)
  n.step(w,'tap Enter;wait 0.30');watch(w);game(w);n.archive(w,w+'-fed');result=stock(w+'-fed')
  assert result[0]==prev[0]+10
  look(w,'D','east');capture(w,'paid');game(w)
 finally:n.step(w,'quit')
 return_to(w+'-continue',w+'-fed','D')
if __name__=='__main__':second(sys.argv[1],south)
