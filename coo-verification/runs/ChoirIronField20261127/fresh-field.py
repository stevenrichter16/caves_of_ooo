from routes import *
start('start-field')
r=current('field-fresh-continue',zone='WorldMap',x=36,y=5,hp=27)
prior=json.loads((ROOT/'field-search-gear.json').read_text())['data']['result']
s=call('enhancement-state','field-fresh-gear')
assert s==prior,(s,prior)
print(s,flush=True)
