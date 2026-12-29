from proof import *
import sys
def play(w,kind):
 with session(w,'../PeatWater20261215/reedbank-drank'):
  a=obs(w,'wait .12','bank')
  assert 'at=16,12 tick=3050 hp=40 ' in a
  if kind in ['heal','resist','injury']: a=obs(w,'coat-control '+kind,'start')
  mire=kind in ['mire','resist','wash']
  for i,k in enumerate(['Numpad7' if mire else 'Numpad4','Period',('Numpad2' if kind=='wash' else 'Numpad3' if mire else 'Numpad6'),'Period']):
   z=obs(w,'tap '+k+';wait .15','after'+str(i))
   if mode(z)!='Normal':print('blocked',mode(z));return
   if i==2 and kind=='mire':
    commit(w,'after2',z)
  log(w)
  if kind!='mire':commit(w,'after3',z)
def again(w,src):
 with session(w,src+'-save'):
  z=confirm(w,src)
  if src=='mire':
   for i in range(10):
    z=obs(w,'tap Period;wait .2','dry'+str(i))
    assert mode(z)=='Normal'
    if 'coat=// ' in line(w,'dry'+str(i)):
     z=obs(w,'tap Period;wait .2','clean');commit(w,'clean',z);log(w);break
if __name__=='__main__':
 for x in sys.argv[1:]:
  method,*args=x.split(':');globals()[method](*args)
