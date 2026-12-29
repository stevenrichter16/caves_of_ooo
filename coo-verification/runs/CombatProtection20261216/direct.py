from fire import *
def packrow(j,clay=False):
 bag.pack(j);bag.select(j,'fire clay' if clay else 'liquid flask')
 if not clay and not any('drench' in row for row in bag.itemopts(j)):
  n.step(j,'tap Escape;wait .24;tap Down;wait .15;tap Enter;wait .3')
 print('item',bag.itemopts(j),flush=True)
def direct(w,action):
 with session(w,'learn-save') as j:
  setup(j,'clay' if action=='clay' else '')
  packrow(j,action=='clay')
  bag.choose(j,{'clay':'smother flames on Kesset','water':'drench Kesset','ground':'pour >>'}[action])
  if action=='ground':
   a=phys(j,'aim','tap Enter;wait .38;tap Up;wait .32',True)
   print([l for l in a.splitlines() if l.startswith('cursor=')],flush=True)
   assert 'cursor=PlaceTarget 37,8 ' in a
  z=phys(j,'after','tap Enter;wait .45',True)
  if mode(z)!='Normal':bag.game(j)
  save(j)
if __name__=='__main__':direct(*sys.argv[1:])
