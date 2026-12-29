import runpy
from drive import *
f=runpy.run_path(str(r/'finish-play.py'))
launch,game,open_item=f['launch'],f['game'],f['open_food']
def bill(who,name):
 step(who,'tap C;tap Numpad1;wait 0.22')
 return snap(who,name)
def note(rows):print('\n'.join(rows)[:950],flush=True)
who='work-at-oven'
launch(who,'origin')
rows=bill(who,'rebuild-offer');note(rows)
step(who,'tap '+key(rows,'rebuild the firebox')+';wait 0.4')
note(snap(who,'after-repair'));game(who)
archive(who,'fixed')
step(who,'quit')
who='working-oven-reloaded';launch(who,'fixed')
rows=bill(who,'cook-at-sill');note(rows)
assert not any('rebuild the firebox' in l for l in rows)
step(who,'tap '+key(rows,'cook')+';wait 0.35')
game(who)
if 'roasted hearthbulb' not in (r/who/'state.txt').read_text():
 raise RuntimeError((r/who/'state.txt').read_text()[:850])
archive(who,'cooked')
step(who,'quit')
who='cooked-continue';launch(who,'cooked')
archive(who,'cooked-reloaded')
open_item(who,'roasted hearthbulb')
cmd(r/'play.py','pick',who,'Examine','wait 0.3;labels cooked-bulbs')
step(who,'quit')
