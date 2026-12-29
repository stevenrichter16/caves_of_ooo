from importlib.machinery import SourceFileLoader
from caravan_helpers import *
from walk import walk
from caravan_media import snap
merchant=SourceFileLoader('earn_tools',str(ROOT/'earn-tools.py')).load_module()

def reply(part):
    d=call('dialogue'); i=next(i for i,label in enumerate(d['choices']) if part.lower() in label.lower())
    key='abcdefghilmnopqrstuvwxyz'[i].upper()
    keys(key); result=call('dialogue')
    if result['choices']==d['choices'] and result['open']:
        keys(key);result=call('dialogue')
    return result

def find_actor(name):
    return next(e for e in call('bank-state')['local'] if name in e['label'] and e['dialogue']=='WellKeeper_1')

def open_chat(target):
    s=call('current');d=(target['x']-s['x'],target['y']-s['y'])
    assert d in merchant.moves,(target,s)
    keys('C',merchant.moves[d]); v=call('world-actions')
    if not any(a['Command']=='Chat' for a in v['rows']):
        if not any(a['Command']=='PickTarget:'+target['ID'] for a in v['rows']):
            merchant.select(v,'PickCell');v=call('world-actions')
        merchant.select(v,'PickTarget:'+target['ID']);v=call('world-actions')
    merchant.select(v,'Chat');return call('dialogue')

e=next(e for e in call('bank-state')['local'] if e['dialogue']=='Elder_Well_1');print(e,flush=True)
open_chat(e);reply('records about repairing');reply("I'll take it");back_out()
s=call('bank-state','received-well-manual');assert any(i['BlueprintName']=='WellMaintenanceManual' for i in s['stock']),s
keeper=find_actor('Dovrin');print(keeper,flush=True)
walk(keeper['x'],keeper['y']+1,'old-keeper-route')
keeper=find_actor('Dovrin');open_chat(keeper);reply('what the well is doing');view=call('dialogue','real-repair-quote')
assert any('manual and silver sand' in t.lower() for t in view['choices']),view
snap('06-real-well-work')
reply('manual and silver sand');back_out()
repaired=call('bank-state','well-repaired');print(repaired['well'],repaired['tick'],repaired['hp'],flush=True)
assert repaired['well']['stage']=='StableRepair' and not any(i['BlueprintName']=='SilverSand' for i in repaired['stock']),repaired
keep('GravelWellRepaired')
