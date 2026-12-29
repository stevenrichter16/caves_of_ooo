from location import *
def equip(w,which,style='keys'):
 if which=='bare':
  mark(w,'view','tap I;wait .26')
  return
 q=mark(w,'choose','tap I;wait .32;tap Space;wait .25;tap Down;wait .22;tap Down;wait .22;tap Enter;wait .29;tap Down;wait .22;tap Enter')
 print(labels(w,'choose').splitlines()[-7:],flush=True)
 assert 'EQUIP TO BODY PART' in labels(w,'choose')
 if which=='cancel':mark(w,'view','tap Escape;wait .27;tap Escape');return
 q=mark(w,'view',('tap Down;wait .2;' if which=='right' else '')+('pad South;wait .31' if style=='pad' else 'tap Enter'))
 print(labels(w,'view').splitlines()[9:32],flush=True)
def run(w,side,loc,extra=''):
 with session(w,'baseline-save'):
  a=obs(w,'wait .09','start')
  assert line(w,'start')==line('baseline','back')
  equip(w,side,'pad' if extra=='pad' else 'keys')
  pair.game(w)
  t=obs(w,'wait .08','ready')
  assert '497 player=62,16/40' in line(w,'ready') and mode(t)=='Normal'
  if side in ['left','right']:assert side+' hand=5072/Buckler' in line(w,'ready'),line(w,'ready')
  if side=='cancel':assert line(w,'start')==line(w,'ready');commit(w,'ready',t);return
  z=obs(w,'aim-roll '+loc+(' '+extra if extra.isdigit() else '')+';wait .18;tap Period;wait .6;read-hits','outcome')
  print(brief(z)[-4:],(r/w/'hits.txt').read_text(),flush=True)
  assert 'tick=507' in z and mode(z)=='Normal'
  log(w);commit(w,'outcome',z)
def reload(w,base):
 with session(w,base+'-save'):
  confirm(w,base)
  if base=="cover":obs(w,"wait .24","field",True)
  mark(w,'again','tap I;wait .29')
  if base=='cover':mark(w,'stats','tap F2;wait .27')
  pair.game(w)
if __name__=='__main__':
 if sys.argv[2]=='re':reload(sys.argv[1],sys.argv[3])
 else:run(*sys.argv[1:])
