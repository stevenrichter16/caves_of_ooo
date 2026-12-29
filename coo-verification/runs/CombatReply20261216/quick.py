from target import *
import pair
def place(s):return next(l for l in s.splitlines() if l.startswith('zone='))
def mode(s):return s.splitlines()[0].split('=')[1]
def packline(s):return next(l for l in s.splitlines() if l.startswith('pack:'))
def act(w,keys,tag,screen=False):
 n.step(w,keys+';wait .36')
 a=state(w);(r/w/(tag+'.txt')).write_text(a)
 print(tag,mode(a),place(a),next((l[:283] for l in a.splitlines() if l.startswith(('focus=', 'forge menu cursor=', 'item menu '))),''),flush=True)
 if screen:n.step(w,'scene '+tag+';wait .21')
 return a
def packcheck(name):
 with session(name,near) as w:
  a=state(w);pair.pack(w);pair.select(w,'liquid flask')
  print('actions',str(pair.itemopts(w))[:365],flush=True)
  pair.choose(w,'throw')
  b=act(w,'tap Enter;wait .19;tap Numpad3','inventory-aim')
  assert mode(b)=='ThrowTargeting' and '60,10' in b
  c=act(w,'tap Escape','inventory-back')
  assert mode(c)=='InventoryOpen' and 'drink water (11/12)' in c and 'throw' in c.lower()
  assert place(a)==place(c) and packline(a)==packline(c) and watch(a)==watch(c)
if __name__=='__main__':packcheck(sys.argv[1])
