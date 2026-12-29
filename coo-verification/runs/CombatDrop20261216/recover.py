from proof import *
def pickup(w,base,at_feet):
 with session(w,base+'-save'):
  z=confirm(w,base)
  if not at_feet:
   a=obs(w,'tap C;wait .18;tap Numpad6;wait .30','offer')
   capture(w,'choice')
  x=obs(w,'tap G;wait .36','pickup')
  if mode(x)=='PickupOpen':
   capture(w,'pick')
   x=obs(w,'tap Enter;wait .45','taken')
   label='taken'
  else: label='pickup'
  print('result',mode(x),line(w,label))
  assert mode(x)=='Normal',mode(x)
  assert 'ground=5071/Dagger' in line(w,'continued')
  assert 'dagger (x2)' not in packline(z) and 'dagger (x2)' in packline(x)
  assert '2708/Dagger' in line(w,label).split(' actor=5070/')[0]
  assert 'ground=5071' not in line(w,label)
  commit(w,label,x);log(w)
if __name__=='__main__':pickup(sys.argv[1],sys.argv[2],sys.argv[3]=='feet')
