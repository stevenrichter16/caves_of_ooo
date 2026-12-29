from plays import *
w=sys.argv[1]
with session(w,field):
 act(w,'watch;rend-setup high;wait .5','ready',False)
 s,_=act(w,'arc-click','mouse')
 if not s.startswith('input=AwaitingDirection'):
  if not s.startswith('input=Normal'):raise Exception('unexpected status')
  act(w,'tap Digit3','keyboard')
 s,o=act(w,'paddirected 0 1 South north','confirmed')
 if s.startswith('input=Normal') and 'cd=29 ' in o:
  n.archive(w,w+'-saved')
