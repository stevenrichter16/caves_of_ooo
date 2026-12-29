from footing import *
before=json.loads((ROOT/'new-ground-result.json').read_text())['data']['result']
fresh=call('groundwire-state','fresh-grounded')
assert fresh==before,(fresh,before)
read_ground('DownArrow','fresh-tile-readout','03-fresh-stone')
print('Fresh Continue matched exact held item, tile charge, clean vessel and water',flush=True)
