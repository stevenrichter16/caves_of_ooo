from depths import *
def case(w):
 start(w,stops+'cave-stone-near')
 try:
  rows=look(w,'D','beside');capture(w,'beside-stairs');assert any('Step onto' in x for x in rows)
  game(w);n.archive(w,w+'-back')
  assert pose(w+'-back',False)==pose(stops+'cave-stone-near',False)
  n.step(w,'tap D;wait 0.25');watch(w)
  rows=look(w,'Period','down');capture(w,'ready')
  assert any(x=='descend stairs' for x in rows)
  n.step(w,'tap F1;wait 0.27');print('reader',capturetext(w,'reading')[:469])
  n.step(w,'tap Escape;wait 0.29');print('return',n.snap(w,'after-info')[:8])
  game(w);n.archive(w,w+'-cancel')
  assert snap(w,w+'-cancel')==snap(w,stops+'cave-stone-on')
  rows=look(w,'Period','down2');n.pick(w,rows,'descend stairs');n.step(w,'wait 0.65');watch(w);game(w)
  capture(w,'landing');n.archive(w,w+'-below')
  assert snap(w,w+'-below')==snap(w,'normal-keys-below')
  print('OK descent')
 finally:n.step(w,'quit')
 c=w+'-next'
 start(c,w+'-below')
 try:
  rows=look(c,'Period','up');capture(c,'up-ready')
  n.pick(c,rows,'ascend stairs');n.step(c,'wait 0.68');watch(c);game(c)
  n.archive(c,w+'-above')
  assert snap(c,w+'-above')==snap(c,'normal-keys-above')
  rows=look(c,'Period','home');assert 'descend stairs' in rows
  print('OK ascent')
 finally:n.step(c,'quit')
if __name__=='__main__':case(sys.argv[1])
