from saltfield import *
src='../CaveStairs20261215/linked-above'
def scout(w):
 start(w,src)
 try:
  check=checkpoint(src)
  assert check[:3]==(9400,'Overworld.12.3.1',(40,12))
  rows=n.cm(w,'Numpad9','near');print('NORTHEAST',rows[-32:],flush=True)
  if 'examine' in ' '.join(rows).lower():
   n.pick(w,rows,'examine');print('INFO',n.snap(w,'examined')[-23:],flush=True)
  game(w);n.archive(w,w+'-back');assert checkpoint(w+'-back')==check
  n.step(w,'tap Numpad9;wait 0.45');watch(w);n.archive(w,w+'-walk')
  assert checkpoint(w+'-walk')[2]==(41,11)
  print('UNDERFOOT',n.cm(w,'Period','standing')[-30:],flush=True)
  game(w);n.step(w,'tap G;wait 0.37');print('GET',n.snap(w,'gather')[-17:],flush=True);watch(w)
  game(w);n.archive(w,w+'-end');print(checkpoint(w+'-end'),flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':scout(sys.argv[1])
