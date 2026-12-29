from drive import *
def open_food(who,needle):
 st=step(who,'tap I;wait 0.3')
 if 'inventory pane=0 ' in st:st=step(who,'tap Tab;wait 0.3')
 def target(st):
  rows=next(l.split(': ',1)[1].split(' | ') for l in st.splitlines() if l.startswith('rows:'))
  cursor=int(re.search(r'cursor=(\d+)',st).group(1))
  available=[(i,row.strip()) for i,row in enumerate(rows) if row.startswith(' ')]
  hit=next(i for i,row in available if row.startswith(needle))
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
if __name__=='__main__':
 who='release-cook'; launch(who,'earned-at-oven')
 d=(r/'oven-dir').read_text()
 step(who,'tap C;tap '+d+';wait 0.35')
 rows=snap(who,'cook-at-rebuilt-oven')
 print(rows,flush=True)
 assert any('hearthbulb' in s for s in rows) and not any('cook food here (2)' in s for s in rows),rows
 action=key(rows,'cook')
 s=step(who,'tap '+action+';wait 0.5');game(who)
 print((r/who/'state.txt').read_text().split('pack:')[1].splitlines()[0],flush=True)
 assert 'roasted hearthbulb' in (r/who/'state.txt').read_text()
 archive(who,'roasted')
 step(who,'quit')
 who='release-continue';launch(who,'roasted')
 archive(who,'roasted-reloaded')
 st=open_food(who,'roasted hearthbulb')
 print(st.split('item menu')[-1][:270],flush=True)
 cmd(r/'play.py','pick',who,'Examine','wait 0.45;labels roast-details')
 game(who)
 open_food(who,'roasted hearthbulb')
 cmd(r/'play.py','pick',who,'eat','wait 0.35')
 game(who)
 archive(who,'supper')
 print((r/who/'state.txt').read_text().split('map:')[0][-650:],flush=True)
 step(who,'quit')
 who='supper-continue';launch(who,'supper')
 archive(who,'supper-reloaded')
 print((r/who/'state.txt').read_text().split('map:')[0][-650:],flush=True)
 step(who,'quit')
