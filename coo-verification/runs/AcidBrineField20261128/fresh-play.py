from play_helpers import *
from caravan_media import snap
s=call('runtime-ready')
assert not s['playing'] and not s['compiling'] and s['root'] is None,s
call('fork-finished','fresh-fork-receipt')
await_ready(lambda s:s['playing'] and s['owned'] and not s['compiling'],55)
call('focus');call('input-playtest');call('setup');call('enable-owned-keyboard')
for _ in range(4):
    if not call('boot-state')['boot']:break
    keys('C');time.sleep(.45)
await_ready(lambda s:s['zone']=='Overworld.15.8.0',35)
new=call('material-state-exact','05-fresh-continued')
paid=json.loads((ROOT/'04-brew-paid.json').read_text())['data']['result']
compare=('ZoneID','x','y','tick','hp','items','gear')
assert all(new[name]==paid[name] for name in compare),[(name,new[name],paid[name]) for name in compare if new[name]!=paid[name]]
relevant=lambda s: sorted((e['ID'],e['volume'],e['capacity'],e['catchLeft']) for e in s['context'] if e['catchLeft'] is not None or e['ID'] in ('11339','12544'))
assert relevant(new)==relevant(paid),(relevant(new),relevant(paid))
print([(i['ID'],i['brew']) for i in new['items'] if i['brew']],relevant(new),flush=True)
