from chase import *
import json
def log(j):
 s=(r/j/'phase.txt').read_text().splitlines()[-1]; print(j,s,flush=True);return s
def current(j,kind,key,tag,img=False):
 z=act(j,key+';wait .43;ear-state '+kind,tag,img);log(j)
 return z
def renew(w,pre,kind,action=None,second=False):
 a=(r/w/pre).read_text()
 with session(w+'-again',w+'-save') as j:
  c=current(j,kind,'wait .15','loaded')
  assert snapshots(c)==snapshots(a),(snapshots(c),snapshots(a))
  def nomoves(s):return s.split(' begins=')[0]+' goal='+s.split(' goal=')[1].split(' thought=')[0]
  assert nomoves(log(j))==nomoves(log(w)),(log(j),log(w))
  n.archive(j,w+'-resaved')
  if action: current(j,kind,action,'follow',second)
 b=check(w+'-save');assert check(w+'-resaved')==b
 (r/(w+'-verified.json')).write_text(json.dumps(b,indent=2)+'\n')
def play(prefix,kind,phase,what,reload=False):
 w=prefix+'-'+kind+'-'+str(phase)+'-'+what
 with session(w,'../CombatGear20261216/proof-cancel-save') as j:
  a=state(w);assert 'tick=497' in a
  current(j,kind,'ear-setup '+kind+(' felt' if what in ('felt','padfelt') else ''),'setup')
  if phase: current(j,kind,('tap Period;wait .25;')*phase+'wait .3','waits')
  key='tap Numpad7' if what in ('step','felt') else 'tap Period' if what=='wait' else 'padstep -1 1'
  b=current(j,kind,key,'after',what!='wait')
  n.archive(w,w+'-save')
 if reload:renew(w,'after.txt',kind,'tap Numpad6' if what in ('felt','padfelt') else 'tap Period',True)
if __name__=='__main__':
 prefix=sys.argv[1]
 for k in sys.argv[2:]:
  a,b,c,*e=k.split('-')
  play(prefix,a,int(b),c,len(e)>0)
