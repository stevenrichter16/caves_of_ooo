from frost_actions import *
before=state('fresh-updated-frozen')
after=json.loads((ROOT/'updated-after-pour.json').read_text())['data']['result']
fields=('zone','x','y','tick','hp','coldResistance','freeze','thaw','moisture','pack','worn','cellCold','layers','footing','nearVents')
assert {k:before[k] for k in fields}=={k:after[k] for k in fields},(before,after)
print('Fresh Continue matched '+', '.join(fields),flush=True)
