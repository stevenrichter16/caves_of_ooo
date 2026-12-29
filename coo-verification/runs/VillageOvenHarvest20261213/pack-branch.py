import importlib.util
from drive import *
spec=importlib.util.spec_from_file_location('finish',r/'finish-play.py');m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
who='pack-use'
m.launch(who,'earned-at-oven');s=m.open_food(who,'hearthbulb ')
menu=s.split('item menu')[-1];print(menu[:500],flush=True)
assert menu.count('over repaired oven')==1,menu
cmd(r/'play.py','pick',who,'cook this stack over repaired oven','wait 0.4')
m.game(who)
assert 'roasted hearthbulb' in (r/who/'state.txt').read_text()
archive(who,'pack-cooked')
print((r/who/'state.txt').read_text().split('map:')[0][-460:],flush=True)
step(who,'quit')
