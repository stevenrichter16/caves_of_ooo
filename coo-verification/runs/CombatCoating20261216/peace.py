from match import *
def line(w,label):return (r/w/(label+'.order')).read_text().strip()
def log(w):
 a=act(w,'tap F2;wait .32','log')
 print('log',mode(a))
 if mode(a)=='LogHistoryOpen':
  bag.capture(w,'report');act(w,'tap Escape;wait .22','back')
def run(w,kind='plain'):
 with session(w,'../CombatOrders20261216/cast-save') as j:
  a=obs(w,'watch;teach-calm;wait .2','before')
  if 'stay' in kind:order(w,'stay','Numpad6',capture=False)
  if 'east' not in kind:
   a=obs(w,'withdraw 40 6;wait .23','approach')
  t=obs(w,'tap Digit6;wait .24','aim')
  if 'cancel' in kind:key='Escape'
  elif 'east' in kind:key='Numpad6'
  else:key='Numpad9'
  b=obs(w,'tap '+key+';wait .6','cast',True)
  if mode(b)!='Normal':print(n.snap(w,'choice')[:32]);return
  for i in range(1,5):
   z=obs(w,'tap Period;wait .24','wait'+str(i),i==4)
  log(w)
if __name__=='__main__':run(sys.argv[1],*sys.argv[2:])
