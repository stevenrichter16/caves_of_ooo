from water import *
fuel='../SillHearthField20261127/archives/FuelAndKindling'
def main(w,src):
 start(w,src)
 try:
  for d in ['D','S','A','W','Numpad7','Numpad3','Numpad1','Numpad9']:
   rows=n.cm(w,d,'look'+d);print('at',d,rows[:11],flush=True)
   if any('build unlit campfire' in t.lower() for t in rows):break
   game(w)
  else:raise RuntimeError('no bare tile')
  print('picked',d,flush=True);n.pick(w,rows,'build unlit campfire');game(w);n.archive(w,w+'-cold')
  for name,term in [('cold','feed coals (1 salvaged'),('fed','relight coals')]:
   rows=n.cm(w,d,name);print(name,rows,flush=True)
   if not any(term in l for l in rows):break
   n.pick(w,rows,term);game(w);n.archive(w,w+'-'+name+'-paid')
  game(w);rows=n.cm(w,d,'end');print('end',rows,flush=True)
  game(w);n.archive(w,w+'-end')
 finally:n.step(w,'quit')
if __name__=='__main__':main('free',fuel)
