from mire import *
def check(w,mode,prefix):
 src='../UnderfootGather20261215/cavern-spire' if mode=='walk' else prefix+'-walk-beside'
 start(w,src)
 try:
  initial=info(src)
  assert initial[3]==(44,17) and initial[1]==2760
  trace(w)
  view(w,'A','spire')
  assert 'Blocks movement on foot.' in ' '.join((r/w/'spire.labels.txt').read_text().split())
  assert keep(w,'read')==initial
  if mode=='walk':
   n.step(w,'tap A;wait 0.25');trace(w);assert keep(w,'beside')==initial
  else:
   n.step(w,'tap W;tap A;wait 0.28');trace(w)
   x=keep(w,'above');assert x[3]==(43,16) and x[1]==2780
   view(w,'S','from-north')
   assert 'Blocks movement on foot.' in ' '.join((r/w/'from-north.labels.txt').read_text().split())
   assert keep(w,'checked')==x
   n.walk(w,w+'-checked',44,21,w+'-wall');trace(w)
   view(w,'S','wall')
   assert '30 / 30' in (r/w/'wall.labels.txt').read_text()
   assert 'Blocks movement on foot.' not in (r/w/'wall.labels.txt').read_text()
  print('PASS',w,flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':check(*args[1:4])
