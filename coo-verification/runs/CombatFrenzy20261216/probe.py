from playf import *
def press(w,mode):
 with session(w,town):
  s,b=act(w,'watch;frenzy-setup '+mode,'ready')
  if mode in ('mouse','pad'):
   if mode=='mouse':
    s,o=act(w,'arc-click','click',True)
   else:
    s,o=act(w,'pad DpadLeft;pad DpadLeft','selection')
    print([l[:136] for l in s.splitlines() if l.startswith('UI GameplayHotbar')])
    assert '[3] Berserk!' in s
    s,o=act(w,'pad West','press',True)
   assert o.startswith('2290 ') and 'cd=99 active=5' in o
   return
  for tag in ['cancel','declined','retry']:
   if tag=='cancel' and mode!='warm':continue
   prefix='allow-buff;' if tag=='retry' else ''
   s,o=act(w,prefix+'tap Digit3',tag+'-command')
   if mode=='warm':
    s,o=act(w,'tap Escape' if tag=='cancel' else 'tap Numpad6',tag+'-cell')
   s,o=act(w,'wait 1.10' if tag=='retry' else 'wait .2',tag,True)
   print('action feedback', [l for l in s.splitlines() if l.startswith('log:')][-5:],flush=True)
   if tag=='retry':
    assert not o.startswith('2280 '),o
   else:
    assert o==b,(b,o)
    if tag=='declined':assert 'did not take effect' in s,s[:414]
if __name__=='__main__':press(*sys.argv[1:])
