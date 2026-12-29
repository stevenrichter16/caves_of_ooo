from footing import *
mode=sys.argv[1]
label=mode+'-baseline'
s=call('gas-state',label+'-shore')
p=call('groundwire-state',label+'-gear')
assert s['zone']=='Overworld.15.8.0' and (s['x'],s['y'])==(43,12) and s['gas'] is None,s
assert any(x['id']=='15125' for x in p['pack']),p
plume=next(i for i in s['items'] if i['gasId']=='marsh-gas' and (i['x'],i['y'])==(44,12) and i['creator']=='11384')
print('Before',s['tick'],s['hp'],'cloud',plume['id'],plume['density'],flush=True)
read_ground('RightArrow',label+'-reader','old-mire-reader' if mode=='bare' else None)
