from relief import *
def reenter():
 w='return-cloud'
 with session(w,'after-step-saved'):
  s,o=step(w,'wait .1','clear')
  assert 'agi22:dv11:raw0:cf:' in o and o.startswith('3850 ')
  s,o=use(w,'murmurpod','throw')
  assert s.startswith('input=ThrowTargeting')
  s,o=step(w,'tap Numpad4','aim',True)
  s,o=step(w,'tap Enter;wait .65','fresh',True)
  assert s.startswith('input=Normal'),s[:130]
  print('CLOUD',stats(s),o[:129])
  if 'agi20:dv8:raw-2:cf' not in o:
   s,o=step(w,'tap Numpad4','dose',True)
  assert 'agi20:dv8:raw-2:cf' in o
  n.archive(w,w+'-saved')
if __name__=='__main__':reenter()
