from helpers import *
def exactstate(w):return (r/w/'state.txt').read_text()
def pick(w,s):
 cmd(r/'play.py','pick',w,s)
 return exactstate(w)
def select(w,words):
 st=exactstate(w)
 m=next(l for l in st.splitlines() if l.startswith('item menu '))
 left,rows=m.split(': ',1)
 idx=rows.split(' | ')
 dest=next(i for i,l in enumerate(idx) if l.startswith(words))
 diff=dest-int(left.split()[-1])
 if diff:step(w, f'rep {abs(diff)} {"Down" if diff>0 else "Up"}')
def observations(w):
 return [l for l in exactstate(w).splitlines() if l.startswith(('observed ','zone='))]
def held(w,which):
 return any(l.startswith('observed '+which.capitalize()+' ') and 'held=True' in l for l in observations(w))
def start(w,which):
 launch(w,'at-forge')
 open_food(w,'glow-quartz')
 select(w,'infuse '+which+' at forge')
 lines=snap(w,'offer')
 assert any(('+2 light radius while '+('held and lit' if which=='torch' else 'equipped')) in line for line in lines),lines[-18:]
 print('quoted',w,observations(w),flush=True)
 pick(w,'infuse '+which+' at forge')
 game(w)
 open_food(w,'glow-quartz-tipped '+which)
 pick(w,'Examine')
 print('EXAMINE',w,snap(w,'examine')[-35:],flush=True)
 game(w)
 open_food(w,'glow-quartz-tipped '+which)
 pick(w,'Equip (auto)')
 if not held(w,which):
  print('EQUIP',w,snap(w,'equip-confirm')[-22:],flush=True)
  step(w,'tap Enter;wait 0.35')
 assert held(w,which),observations(w)
 game(w)
 archive(w,'equipped-'+which)
 print('equipped',w,observations(w),flush=True)
 step(w,'quit')
if __name__=='__main__':
 w=sys.argv[1]
 start(w,sys.argv[2])
