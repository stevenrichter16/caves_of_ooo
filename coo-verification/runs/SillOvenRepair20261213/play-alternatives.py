import runpy
from drive import *
f=runpy.run_path(str(r/'finish-play.py'))
launch,game,open_item=f['launch'],f['game'],f['open_food']
who='without-guide';launch(who,'origin')
s=open_item(who,"oven builder")
print('menu',s.split('item menu')[-1][:500],flush=True)
cmd(r/'play.py','pick',who,'Drop','wait 0.3');game(who)
step(who,'tap C;tap Numpad1;wait 0.25')
rows=snap(who,'missing-guide')
print('missing',rows,flush=True)
assert any('guide' in row.lower() for row in rows),rows
game(who);archive(who,'without-guide-state')
step(who,'quit')
who='farmer-help';launch(who,'farmer-origin')
rows=chat(who,'A','farmer-offer')
print('farmer',rows,flush=True)
rows=choose(who,rows,"I have the guide",'farmer-bill')
print('farmer bill',rows,flush=True)
rows=choose(who,rows,'rebuild the firebox','farmer-paid')
print('farmer paid',rows,flush=True)
game(who);archive(who,'farmer-fixed')
step(who,'quit')
