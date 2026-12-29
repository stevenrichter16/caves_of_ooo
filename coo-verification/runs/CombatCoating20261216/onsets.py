from passage import *
import re
import struct
origin='../CombatPassage20261216/next-last-step'
snake='../CombatDamage20261216/low-foe-after1'
def observe(s):
 return [l for l in s.splitlines() if l.startswith('tracked ') and ('dead=True' in l or ' new= ' not in l)]
def livecheck(s):
 for i,l in enumerate(brief(s)):
  if ' is killed by ' in l:
   subject=l.split(' is killed by ')[0]
   later=brief(s)[i+1:]
   assert not any(x.startswith(subject+end) for x in later for end in [' is bleeding!',' is stunned!',' is confused!',' is poisoned!',' is electrified!',' is frozen!']), (subject,later)
def location(s):return s.splitlines()[1]
def capture_scene(w,label):
 n.step(w,'scene '+label+';wait .21')
 (r/w/(label+'.txt')).write_text(state(w))
def checkyard(start=0,count=5):
 saved=None
 for i in range(start,start+count):
  with session('crowd-'+str(i),origin) as w:
   pre=state(w)
   assert 'at=40,16 tick=50' in pre
   assert 'tracked 2071 marlback scrabbler' in pre,pre[-1800:]
   n.step(w,'tap S;wait .58')
   s=state(w);assert 'at=40,17 tick=60 hp=40' in s
   print(w,location(s),observe(s),brief(s)[-6:],flush=True)
   livecheck(s)
   new=[l for l in observe(s) if 'dead=True' in l and re.search(r'new=[^ ]*(Bleeding|Stunned|Confused)Effect',l)]
   if new or i==start:
    capture_scene(w,'outcome')
    n.archive(w,w+'-after')
    saved=w
   if new:
    print('confirmed post-hit condition on defeated subject',new,flush=True)
    break
 if saved:
  with session('continued-'+saved,saved+'-after') as b:
   old=brief((r/saved/'outcome.txt').read_text())
   s=state(b)
   assert 'at=40,17 tick=60 hp=40' in s
   assert old[-4:]==brief(s)[-4:] or old[-4:]==brief(s)[-5:-1],(brief(s)[-5:],old[-4:])
   livecheck(s)
   print(b,location(s),brief(s)[-4:],flush=True)
   n.step(b,'tap W;wait .43')
   s=state(b);assert 'at=40,16 tick=70' in s
   print('retreat',location(s),brief(s)[-2:],flush=True)
   n.archive(b,saved+'-retreat')
def living():
 start='../CombatYard20261216/first-walk'
 with session('survivor',start) as w:
  for i in range(4):
   n.step(w,'tap S;wait .46')
   s=state(w);print(w,location(s),observe(s),brief(s)[-2:],flush=True)
   if any('dead=False' in l and 'BleedingEffect' in l.split(' prior=')[0] for l in observe(s)):
    capture_scene(w,'living-wound')
    break
def direct():
 with session('last-point',snake) as w:
  old=state(w);assert 'tick=3720 hp=16' in old
  n.step(w,'tap Numpad9;wait .58')
  s=state(w);print(w,location(s),observe(s),brief(s)[-9:],flush=True)
  assert 'tick=3730' in s
  if 'sari-snake is killed by you!' in brief(s)[-9:]:
   k=max(i for i,x in enumerate(brief(s)) if 'is killed by you!' in x)
   assert brief(s)[k+1]=='You gain 21 XP.'
   assert not any('sari-snake is ' in x for x in brief(s)[k+1:]),brief(s)[-8:]
   capture_scene(w,'credit')
  n.archive(w,'paid')
 with session('paid-again','paid') as w:
  n.step(w,'tap Period;wait .43')
  n.archive(w,'paid-held')
  print(w,location(state(w)),brief(state(w))[-5:],flush=True)
 for path in (snake,'paid','paid-held'):
  a=read(r/path);b=a['player'];key=a['string']('Experience')*2+b'\x01\x00'
  print('XP',path,a['metadata']['Turn'],struct.unpack_from('<i',b,b.index(key)+len(key))[0],flush=True)
if __name__=='__main__':
 for op in sys.argv[1:]:globals()[op]()
