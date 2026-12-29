from actionsquick import *
single='../CombatQuickThrow20261216/live-flask-save'
def replay(w,source,cmd,save=False):
 with session(w,source) as j:
  a=state(w);(r/w/'initial.txt').write_text(a)
  if cmd=='flask':
   startpick(w,True)
   cmd='pad South'
  elif cmd=='point':
   cmd='paddirected 1 -1 LeftShoulder aim'
  n.step(w,'watch;'+cmd+';wait 1.25')
  b=state(w);(r/w/'end.txt').write_text(b)
  print(w,place(a),place(b),mode(b),watch(b),contacts(w)[:5],flush=True)
  print('result',brief(b)[-9:],flush=True)
  capture_scene(w,'response')
  if save and mode(b)=='Normal':n.archive(w,w+'-save')
  return b
def back(w):
 with session(w+'-again',w+'-save') as j:
  b=state(j);print(w,'continued',place(b),watch(b),brief(b)[-5:],flush=True)
  assert place(b)==place((r/w/'end.txt').read_text()) and packline(b)==packline((r/w/'end.txt').read_text())
  capture_scene(j,'continued')
  n.archive(j,w+'-again-save')
 assert peek(w+'-save')==peek(w+'-again-save')
if __name__=='__main__':
 p=sys.argv[1]
 for step in sys.argv[2:]:
  current=single if 'solo' in step else near
  cmd='tap Period' if 'wait' in step else 'tap Numpad3' if 'swing' in step else 'point' if 'point' in step else 'flask'
  b=replay(p+step,current,cmd,p!='old-')
  if p!='old-' and mode(b)=='Normal':back(p+step)
