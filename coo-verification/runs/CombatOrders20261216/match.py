from orderplay import *
def order(w,tag='stay',key='Numpad8',kind='keyboard',want='stay here',capture=False):
 a=ask(w,tag+'-menu',key,capture)
 cmd={'cancel':'pad East','pad':'pad South','mouse':'aid-click'}.get(kind,'tap '+n.key(a,want))
 return obs(w,cmd,tag,True)
def face(w,s):
 o=(r/w/'order.txt').read_text().splitlines()[-1]
 a,b,c,d=map(int,re.search(r'player=(\d+),(\d+)/\d+ 10070=(\d+),(\d+)',o).groups())
 assert max(abs(c-a),abs(d-b))==1,o
 return 'Numpad'+str(5+3*(b-d)+c-a)
def play(w,kind):
 with session(w,'recruit-save') as j:
  a=obs(w,'wait .1','loaded')
  if kind in ('self','before','melee'):order(w,capture=True)
  if kind in ('self','melee'):
   obs(w,'arrival 37 7','hostile',True)
   for i in range(5):obs(w,'tap Period','turn'+str(i+1),i in (0,3))
  elif kind in ('chase','before','free'):
   obs(w,'arrival 41 9 6','hostile',True)
   s=obs(w,'tap Digit5;wait .32;tap Numpad6','bolt',True)
   if mode(s)!='Normal':print(n.snap(w,'confirm')[:37]);return
   if kind=='chase':order(w,'ordered',face(w,s),capture=True)
   for i in range(2):obs(w,'tap Period','turn'+str(i+1),True)
  elif kind=='direct':
   obs(w,'arrival 38 10 6','hostile',True)
   s=obs(w,'tap Numpad3','swing',True)
   if mode(s)!='Normal':print(n.snap(w,'confirm')[:35]);return
   order(w,'ordered',face(w,s),capture=True)
   for i in range(2):obs(w,'tap Period','turn'+str(i+1),True)
  save(w)
if __name__=='__main__':
 for name in sys.argv[1:]: play(name,name.split('-')[-1])
