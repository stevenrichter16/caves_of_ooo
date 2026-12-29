from outfitcase import *
origin='../CombatRange20261216/marsh-out'
def labels(w,name):
 return (r/w/(name+'.labels.txt')).read_text()
def leave(w,s):
 for j in range(4):
  if s.startswith('input=Normal'):return s
  assert s.startswith('input=InventoryOpen'),s[:180]
  s=rec(w,'tap Escape','exit'+str(j))
 assert s.startswith('input=Normal'),s[:180]
 return s
def finditem(w,name,remove=False):
 keys='tap I;wait 0.22;'+('tap E;wait 0.22;' if remove else '')+'tap Tab;wait 0.22;tap Slash;wait 0.21;'+';'.join('tap '+v.upper() for v in name)+';wait 0.25;tap Enter;wait 0.19;tap Enter'
 s=rec(w,keys,'select')
 acts=next(x.split(': ',1)[1].split(' | ') for x in s.splitlines() if x.startswith('actions:'))
 return acts
def action(acts,kind):
 index=next(i for i,t in enumerate(acts) if kind in t.split())
 return 'rep '+str(index)+' Down;wait 0.16;tap Enter;wait 0.55' if index else 'tap Enter;wait 0.55'
def confirm(w,src):
 start(w,src)
 try:
  s=rec(w,'tap I','continued')
  assert 'slots: Body leather armor' in s and 'AV 7   DV 9' in labels(w,'continued')
  assert 'tick=24417 hp=9' in s
  s=rec(w,tab,'cards',True)
  assert 'Use B (1 turn)' in labels(w,'cards')
  assert 'Already equipped, free' in labels(w,'cards')
  print('KEPT',w,flush=True)
 finally:n.step(w,'quit')
def missing(w,src):
 start(w,src)
 try:
  acts=finditem(w,'armor',True);s=rec(w,action(acts,'drop'),'dropped')
  s=leave(w,s);print('DROP',s[:92],flush=True)
  n.archive(w,w+'-ground')
  s=rec(w,'tap I;wait 0.24;'+tab+';wait 0.28;tap Down;wait 0.19;tap Enter;wait 0.19;tap Down','missing',True)
  assert 'Missing item: leather armor' in labels(w,'missing'),labels(w,'missing')[-620:]
  assert 'Carry the original item' in labels(w,'missing')
  refused=rec(w,'tap Enter','refusal')
  assert 'slots: Body (empty)' in refused and brief(refused)==brief(s)
  s=leave(w,refused)
  s=rec(w,'tap G;wait 0.55','retrieve')
  if s.startswith('input=Normal'):
   s=rec(w,'tap I;wait 0.24;'+tab+';wait 0.2;tap Enter;wait 0.21;tap Down','found',True)
   assert 'Use A - Loadout 1 (1 turn)' in labels(w,'found')
   s=rec(w,'wear-click;wait 0.65','puton')
   if s.startswith('input=Normal'):
    n.archive(w,w+'-recovery')
    print('RETRIEVED',w,flush=True)
 finally:n.step(w,'quit')
def controller(w,src):
 start(w,src)
 try:
  s=rec(w,'tap I;wait 0.25;tap E;wait 0.24;'+tab+';wait 0.28;pad South;pad DpadDown','pad',True)
  assert 'Use A - Loadout 1 (1 turn)' in labels(w,'pad')
  t=rec(w,'pad East','cancel')
  assert brief(t)==brief(s) and 'slots: Body (empty)' in t and 'COMMANDS' not in labels(w,'cancel')
  t=rec(w,'pad South;pad DpadDown;pad South;wait 0.71','committed')
  assert t.startswith('input=Normal') and 'tick=24427 ' in t and 'You ready Loadout 1.' in messages(t)
  n.archive(w,w+'-with')
  print('PAD OK',w,flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':
 src=sys.argv[1]+'-command-archived'
 for i,fn in enumerate((confirm,missing,controller)):
  try:fn(sys.argv[1]+'-'+fn.__name__,src)
  except Exception:
   import traceback;traceback.print_exc()
