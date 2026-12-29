from proof import *
def bolt(w):
 with session(w,'../CombatPeace20261216/long-save') as j:
  a=obs(w,'watch;wait .2','loaded')
  assert '12619=40,6/14 ' in line(w,'loaded')
  b=obs(w,'tap Digit5;wait .28;tap Numpad9;wait .65','impact',True)
  assert mode(b)=='Normal' and 'electric shock damage' in b,brief(b)
  log(w);commit(w,'impact',b)
def illness(w,kind):
 with session(w,'../CombatOrders20261216/recruit-save') as j:
  a=obs(w,'expose '+kind+';wait .21','condition')
  assert 'True' in (r/w/'added.txt').read_text()
  b=obs(w,'tap Period;wait .33','first',True)
  c=obs(w,'tap Period;wait .32','second')
  assert ('poison gas damage' if kind=='gas' else 'fungal infection damage') in c,brief(c)
  log(w);commit(w,'second',c)
def checkstate(w,src):
 with session(w,src+'-save') as j:
  a=confirm(w,src)
  if 'arc' in src or 'gas' in src or 'fungus' in src:
   b=obs(w,'tap Period;wait .34','next',False)
   log(w)
if __name__=='__main__':
 for spec in sys.argv[1:]:
  print('RUN',spec,flush=True);fn,*args=spec.split(':');globals()[fn](*args)
