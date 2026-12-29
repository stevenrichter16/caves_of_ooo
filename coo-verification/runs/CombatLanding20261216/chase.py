from steps import *
well='../RecoveryCause20261216/dose-1-paid'
def walk(w,seed,keys):
 start(w,seed)
 try:
  print(rows(state(w)),flush=True)
  for i,key in enumerate(keys.split()):
   tag='step'+str(i+1)
   s=act(w,key,tag,i>=6)
   print('BODIES',re.findall(r'(?:sari-snake|mosshulk|wine.leaf sundew)[^;\n]*',next((l for l in s.splitlines() if l.startswith('see:')),'')),flush=True)
   if not s.startswith('input=Normal\n') or 'hp=0 ' in s:break
   if 'at=55,16 ' in s:
    n.archive(w,w+'-edge')
    break
   if 'RootedEffect' in s:break
  if s.startswith('input=Normal\n') and 'hp=0 ' not in s:n.archive(w,w+'-end')
 finally:n.step(w,'quit')
if __name__=='__main__':walk('pursuit',well,'Numpad1 Numpad1 Numpad1 Numpad1 S S S')
