from fire import *
from again import check
source='../CombatDouse20261216/learn-save'
def obs(w,keys,name,shot=False):
 s=act(w,keys+';wait .31;read-order',name,shot)
 o=(r/w/'order.txt').read_text().splitlines()[-1]
 (r/w/(name+'.order')).write_text(o+'\n')
 print(name,mode(s),o,brief(s)[-2:],flush=True)
 return s
def ask(w,tag='choose',key='Numpad8',capture=True):
 s=obs(w,'tap C;wait .16;tap '+key+';wait .25',tag)
 if capture:bag.capture(w,tag+'-menu')
 a=n.snap(w,tag+'-labels');print(a[:36],flush=True)
 return a
def recruit(w):
 with session(w,source) as j:
  a=obs(w,'orders-setup;wait .22;tap Digit4','offer')
  b=obs(w,'tap Numpad8','answered',True)
  if mode(b)!='Normal':print(n.snap(w,'choice')[:36]);return
  if 'recruited=True' in (r/w/'answered.order').read_text():
   save(w);ask(w)
if __name__=='__main__':recruit(sys.argv[1])
