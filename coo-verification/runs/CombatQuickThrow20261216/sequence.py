from passage import *
pd='../CombatPassage20261216/'
source='../CombatDamage20261216/low-foe-after1'
def witness(name='witness',src=pd+'next-last-step'):
 with session(name,src) as w:
  print('start',state(w).splitlines()[1],flush=True)
  s=checkpoint(w,'tap S;wait .56','exchange','at=40,17 tick=60')
  print(*brief(s)[-10:],sep='\n',flush=True)
  n.archive(w,w+'-end')
def reopen(name='witness'):
 with session(name+'-again',name+'-end') as w:
  s=state(w)
  print('again',s.splitlines()[1],brief(s)[-5:],flush=True)
  original=brief((r/name/'exchange.txt').read_text())
  assert original[-4:]==brief(s)[-4:] or original[-4:]==brief(s)[-5:-1],(original[-4:],brief(s)[-5:])
  n.archive(w,name+'-kept')
def low(w,cmd):
 with session(w,source) as w:
  old=state(w);assert 'HP 1/14' in old and 'tick=3720 hp=16' in old
  s=checkpoint(w,cmd+';wait .64','last','tick=3730')
  print('low',w,*brief(s)[-8:],sep='\n',flush=True)
  n.archive(w,w+'-paid')
def back(w):
 with session(w+'-again',w+'-paid') as b:
  s=state(b);print('load',s.splitlines()[1],brief(s)[-5:],flush=True)
  assert 'tick=3730 ' in s and 'actor: sari-snake' not in s
  assert brief(s)[-13:].count('You gain 21 XP.')==1 and brief(s)[-13:].count('sari-snake is killed by you!')==1
  n.step(b,'tap Period;wait .41')
  assert 'tick=3740 ' in state(b) and brief(state(b))[-13:].count('You gain 21 XP.')==1
  n.archive(b,w+'-kept')
def hand():
 low('direct','tap Numpad9')
def wait():
 low('bleed','tap Period')
def yard():
 with session('survival',at_yard+'checked-haul-save') as w:
  n.step(w,'tap D;wait .55')
  s=state(w);print('yard',s.splitlines()[1],brief(s)[-5:],flush=True)
  assert 'tick=507' in s and 'marlback scrabbler' in s
if __name__=='__main__':
 args=sys.argv[1:]
 for func in args:
  if func.startswith('back-'):back(func[5:])
  else:globals()[func]()
