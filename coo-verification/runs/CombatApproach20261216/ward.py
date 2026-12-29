from yard import *
import re,os
def ward(case):
 w=os.environ.get('WARD_LABEL','ward-before-')+case
 with session(w,'north-save') as j:
  a=act(j,'watch;gleam-observe '+case+';wait .26','initial')
  b=(r/j/'gleam.txt').read_text().splitlines()[-1]
  print(case,'setup',b,flush=True)
  assert tick(a)==3820 and mode(a)=='Normal' and 'slot=3 cd=0' in b,b
  z=act(j,'tap Digit4;wait 1.7;gleam-observe check','result')
  print(case,mode(z),place(z),brief(z)[-8:],flush=True)
  c=(r/j/'gleam.txt').read_text().splitlines()[-1]
  print(case,'outcome',c,flush=True)
  if mode(z)=='Normal':
   if case in ('mixed','clean','actor','many'):
    report=act(j,'tap F2;wait .34','history')
    if mode(report)=='LogHistoryOpen':
     capture(j,'report');act(j,'tap Escape;wait .18','returned')
   n.archive(j,j+'-save')
def reload_ward(who):
 with session('continued-'+who,who+'-save') as j:
  z=act(j,'watch;gleam-observe check;wait .21','continued')
  a=(r/who/'gleam.txt').read_text().splitlines()[-1];b=(r/j/'gleam.txt').read_text().splitlines()[-1]
  print(who,place(z),b,flush=True)
  assert a==b,(a,b)
if __name__=='__main__':
 for arg in sys.argv[1:]:
  if arg.startswith('reload-'):reload_ward(arg[7:])
  else:ward(arg)
