from compare import *
def read(w,bp):
 return next(l for l in observations(w) if l.startswith("observed "+bp+" "))
def shottext(w,label,phrase):
 for page in range(1,5):
  t=snap(w,label+str(page))
  s=' '.join(t)
  if phrase.lower() in s.lower(): return
  if not any('Next page' in l for l in t): break
  step(w,'tap Right;wait 0.3')
 raise AssertionError(s[-1900:])
def torch():
 w='continued-lit'
 launch(w,'equipped-torch')
 print('continued lit',observations(w),flush=True)
 assert 'held=True light=True radius=8' in read(w,'Torch')
 assert 'GlowQuartz 2720 stack=4' in read(w,'GlowQuartz')
 open_food(w,'glow-quartz-tipped torch')
 pick(w,'extinguish ')
 game(w)
 assert 'held=True light=False radius=8' in read(w,'Torch'), observations(w)
 archive(w,'out-torch')
 print('extinguished',observations(w),flush=True);step(w,'quit')
 w='continued-out'
 launch(w,'out-torch')
 assert 'held=True light=False radius=8' in read(w,'Torch'),observations(w)
 open_food(w,'glow-quartz-tipped torch');pick(w,'Examine')
 shottext(w,'out-reader','held and lit')
 print('continued dark',observations(w),flush=True)
 step(w,'quit')
def dagger():
 w='continued-dagger'
 launch(w,'equipped-dagger')
 assert 'held=True light=True radius=2' in read(w,'Dagger'),observations(w)
 assert 'GlowQuartz 2720 stack=4' in read(w,'GlowQuartz')
 print('continued dagger',observations(w),flush=True)
 open_food(w,'glow-quartz-tipped dagger');pick(w,'Examine')
 shottext(w,'dagger-reader','light radius while equipped')
 game(w);open_food(w,'glow-quartz-tipped dagger');pick(w,'Unequip');game(w)
 assert 'held=False light=True radius=0' in read(w,'Dagger'),observations(w)
 archive(w,'stowed-dagger')
 print('stowed',observations(w),flush=True);step(w,'quit')
if __name__=='__main__':
 (torch if sys.argv[1]=='torch' else dagger)()
