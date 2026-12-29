from steps import *
caught='dew1-end'
def trial(w,inputkeys):
 start(w,caught)
 try:
  print(w,'initial',rows(state(w))[:155])
  for i,key in enumerate(inputkeys.split()):
   st=act(w,key,'try'+str(i))
   if not st.startswith('input=Normal\n') or 'hp=0 ' in st:break
   if 'tick=3700 ' not in st:
    n.archive(w,w+'-out');break
 finally:n.step(w,'quit')
if __name__=='__main__':
 trial('turnback','D S W Numpad9 Period')
 trial('wait','Period')
