from importlib.machinery import SourceFileLoader
from caravan_helpers import *
from walk import walk
from caravan_media import snap
merchant=SourceFileLoader('earn_tools',str(ROOT/'earn-tools.py')).load_module()
s=call('shop-state');assert s['zone']=='Overworld.3.6.0',s
keys('LeftShift+Comma',*(['Numpad3']*4+['RightArrow']*3),'LeftShift+Period')
s=call('bank-state','entered-sill');assert s['zone']=='Overworld.10.10.0' and not s['deposit']['spent'],s
print('Sill',s['tick'],s['hp'],s['deposit'],flush=True)
if not any(o['BlueprintName']=='LiquidFlask' for o in s['stock']):
 flask=merchant.buy('LiquidFlask');assert flask
s=call('bank-state');assert any(o['BlueprintName']=='HandSieve' for o in s['stock'])
at=(s['deposit']['x'],s['deposit']['y']-1)
walk(*at,'at-sill-bank')
before=call('bank-state','covered-bank')
assert before['deposit']['v'] and before['deposit']['waters'][0]['vol']==12,before
snap('02-covered-pocket')
keys('C','DownArrow');view=call('world-actions','covered-pool-menu')
row=next(r for r in view['rows'] if r['Command'].startswith('FillLiquidVessel|'+before['deposit']['waters'][0]['ID']))
merchant.select(view,row['Command'])
after=call('bank-state','exposed-bank')
assert after['deposit']['waters']==[] and after['deposit']['v'] and not after['deposit']['spent'],after
assert any(o['BlueprintName']=='LiquidFlask' and o['vol']==12 for o in after['stock']),after
keys('C','DownArrow');menu=call('world-actions','old-exposed-bank-menu')
assert any(r['Command']=='Harvest' for r in menu['rows']) and not any(r['Command']=='GatherSillBankGravel' for r in menu['rows']),menu
back_out();keep('ExposedBank')
print('Matched ordinary checkpoint',after['tick'],after['hp'],after['purse'],flush=True)
print(call('stop','old-bank-stop'),flush=True)
await_ready(lambda s:not s['playing'] and not s['compiling'] and s['root'] is None,40)
