from steps import *
def spring(w):
 start(w,'pursuit-edge')
 try:
  st=act(w,'Numpad1','snag')
  print(next((l[:600] for l in st.splitlines() if l.startswith('see:')),''),flush=True)
  if not st.startswith('input=Normal') or 'hp=0 ' in st:return False
  n.archive(w,w+'-end')
  if not 'RootedEffect' in st:return False
  st=act(w,'D','east')
  print(next((l[:600] for l in st.splitlines() if l.startswith('see:')),''),flush=True)
  return True
 finally:n.step(w,'quit')
if __name__=='__main__':
 for i in range(1,6):
  if spring('dew'+str(i)):break
