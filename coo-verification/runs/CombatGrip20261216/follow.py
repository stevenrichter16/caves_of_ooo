from peace import *
def trial(w):
 with session(w,'../CombatOrders20261216/recruit-save') as j:
  a=obs(w,'watch;teach-calm;arrival 37 7;wait .16','start')
  for i in range(6):
   b=obs(w,'tap Period;wait .22','bite'+str(i))
   if 'top=KillGoal target=12619' in line(w,'bite'+str(i)):break
  else:raise RuntimeError('No hunt')
  z=obs(w,'withdraw 40 6;wait .25','ready')
  save(w)
  b=obs(w,'tap Digit6;wait .32;tap Numpad9;wait .44','cast',True)
  for i in range(1,4):
   z=obs(w,'tap A;wait .35','walk'+str(i),i==3)
  log(w)
if __name__=='__main__':trial(sys.argv[1])
