from seedbaseline import *
def show(w,src,shot):
 start(w,src)
 try:
  prior=checkpoint(src);inspect(src)
  rows=look(w,'Period','top');assert 'campfire underfoot' in rows
  capture(w,shot)
  n.pick(w,rows,'campfire underfoot')
  sub=n.snap(w,'picked')
  if w in ('reading','chilly'):capture(w,'rest-here')
  print(w,sub[:20],flush=True)
  game(w);n.archive(w,w+'-back');assert checkpoint(w+'-back')==prior;inspect(w+'-back')
 finally:n.step(w,'quit')
if __name__=='__main__':
 base='../RestTiming20261215/'
 show('reading',base+'loose-at-fire','leave-the-book')
 show('growing',base+'seed-fire-after','leave-the-crop')
 show('chilly','cold-dropped','fire-under-book')
