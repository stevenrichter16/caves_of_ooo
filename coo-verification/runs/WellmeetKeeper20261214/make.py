from quiet import *
from helpers import open_food
def carried(src):
 a=read(r/src);f=a['field_ref'];return {i:[bp,f(b,'StackCount') or 1] for i,bp,b in a['entries'].values() if f(b,'InInventory')==a['pid'] and bp in ('WardOil','FireMoss','LampOil','PaleSalt','LanternOilRecipe')}
def main():
 w='first-batch';start(w,'at-still');open_food(w,'lantern oil recipe');print('old paper in new runtime',next(s for s in state(w).splitlines() if s.startswith('item menu')),flush=True);close(w)
 rows=n.cm(w,'S','new-still');print('new still choices',rows,flush=True)
 for j in range(3):
  if any('make ward oil' in t.lower() for t in rows):break
  n.step(w,'tap PageDown;wait 0.18');rows=n.snap(w,'still-scroll'+str(j));print('more',rows[:32],flush=True)
 if not any('make ward oil' in s.lower() for s in rows):return
 capture(w,'first-ward-batch');n.pick(w,rows,'make ward oil');print('after',n.snap(w,'made')[-14:],flush=True);close(w);n.archive(w,'one-made')
 items=carried('one-made');print('outputs',items,flush=True);assert sum(x[1] for x in items.values() if x[0]=='WardOil')==2
 n.step(w,'quit');start('continue-made','one-made');n.archive('continue-made','made-again');assert carried('made-again')==items;n.step('continue-made','quit')
if __name__=='__main__':main()
