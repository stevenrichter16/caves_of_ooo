from verifyheld import *
def trial(w,src,count,save=True):
 start(w,src)
 try:
  st=shot(w,'','entered');report(st)
  for i in range(count):
   st=shot(w,'tap Period;wait 0.25','wait'+str(i+1));report(st)
   if not st.startswith('input=Normal\n') or 'hp=0 ' in st:break
   if save:n.archive(w,w+'-after'+str(i+1))
 finally:n.step(w,'quit')
if __name__=='__main__':
 trial('low-foe','../CombatAcid20261216/rinseacid-paid',3)
 trial('low-self','../CombatRetreat20261216/diagonal-paid',2)
