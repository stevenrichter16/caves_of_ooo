from play_helpers import *
before=json.loads((ROOT/'worn-final-after.json').read_text())['data']['result']
saved=call('gas-state','fresh-worn-contact')
for key in ('zone','x','y','tick','hp','gas','torch','pad'):
    assert saved[key]==before[key],(key,saved[key],before[key])
assert saved['gas']['source']=='11384',saved
s=call('groundwire-state','fresh-worn-gear')
assert any(i['id']=='15125' for i in s['equipped']),s
print('Fresh Continue kept poison, hood, HP and exact source',saved['tick'],saved['hp'],saved['gas'],flush=True)
