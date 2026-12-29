from peace import *
def encounter(w,kind):
 src='../CombatOrders20261216/'+('defend' if 'reply' in kind else 'recruit')+'-save'
 with session(w,src) as j:
  a=obs(w,'watch;teach-calm;wait .16','start')
  if 'reply' in kind:
   a=obs(w,'withdraw 38 8;wait .22','adjacent')
  else:
   a=obs(w,'arrival 38 9 12;wait .25','arrival')
   b=obs(w,'tap Numpad6;wait .52','hit')
   if mode(b)!='Normal':print(n.snap(w,'prompt')[:35]);return
   a=obs(w,'withdraw 40 6;wait .23','withdrawn')
  t=obs(w,'tap Digit6;wait .24','aim')
  b=obs(w,'tap Numpad9;wait .4','cast',True)
  if mode(b)!='Normal':print(n.snap(w,'choice')[:32]);return
  for i in range(1,5):
   z=obs(w,'tap Period;wait .22','wait'+str(i),i==4)
  log(w)
if __name__=='__main__':
 for w in sys.argv[1:]:encounter(w,w)
