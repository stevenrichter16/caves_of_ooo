from drive import *
def open_food(who,needle):
 st=step(who,'tap I;wait 0.3')
 if 'inventory pane=0 ' in st:st=step(who,'tap Tab;wait 0.3')
 def target(st):
  rows=next(l.split(': ',1)[1].split(' | ') for l in st.splitlines() if l.startswith('rows:'))
  cursor=int(re.search(r'cursor=(\d+)',st).group(1))
  available=[(i,row.strip()) for i,row in enumerate(rows) if row.startswith(' ')]
  hit=next(i for i,row in available if row.lower().startswith(needle.lower()))
  return next(j for j,(i,_) in enumerate(available) if i==hit)-next(j for j,(i,_) in enumerate(available) if i==cursor)
 n=target(st)
 if n:step(who,f'rep {abs(n)} {"Down" if n>0 else "Up"}')
 return step(who,'tap Enter;wait 0.3')
def game(who):
 for i in range(5):
  if 'input=Normal\n' in (r/who/'state.txt').read_text(): return
  step(who,'tap Escape;wait 0.25')
 raise RuntimeError((r/who/'state.txt').read_text()[:220])
def launch(who,src):
 cmd(r/'play.py','start',who,src)
 print(step(who,'wait 0.6;tap C;wait 0.9').splitlines()[:2],flush=True)
