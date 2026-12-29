from caravan_helpers import *
from caravan_media import snap

def begin(fork, receipt):
    s=call('runtime-ready')
    assert not s['playing'] and not s['compiling'] and s['root'] is None,s
    call(fork,receipt)
    await_ready(lambda r:r['playing'] and r['owned'] and not r['compiling'],50)
    call('focus');call('input-playtest');call('setup');call('enable-owned-keyboard')
    for _ in range(5):
        if not call('boot-state')['boot']:break
        keys('C');time.sleep(.45)
    await_ready(lambda r:r['zone']=='Overworld.16.11.0',35)

def torch(s):return next(e for e in s['nearby'] if e['ID']=='12905')

def lamps(s):return sorted((e['ID'],e['x'],e['y'],e['light']) for e in s['nearby'] if e['BlueprintName']=='SlipEastLamp')

if sys.argv[1]=='candidate':
    begin('fork-dark','fork-receipt')
    base=call('road-state','candidate-before')
    original=json.loads((ROOT/'dark-at-paid-road.json').read_text())['data']['result']
    assert (base['x'],base['y'])==(48,11) and all(base[k]==original[k] for k in ('hp','money','paid','tick')),base
    assert torch(base)==torch(original) and not torch(base)['light'] and lamps(base)==lamps(original),base
    before=call('light-state','road-light-before')
    keys('C','U')
    view=call('world-actions','paid-lamp-wick-menu')
    row=next(r for r in view['rows'] if r['Command'].startswith('LightTorchAtWick|'))
    assert not row['IsDisabled'] and row['Command'].endswith('|12919') and '12905' in row['Command'],row
    nav=view
    while nav['selected']!=row['Display']:
        names=[e['Display'] for e in nav['rows']]
        keys('DownArrow' if names.index(nav['selected'])<names.index(row['Display']) else 'UpArrow')
        nav=call('world-actions')
    snap('02-wick-option')
    keys('Enter')
    paid=call('road-state','wick-paid')
    print('Wick took one turn',paid['tick'],paid['hp'],torch(paid),lamps(paid),flush=True)
    assert (paid['x'],paid['y'])==(48,11) and paid['tick']==base['tick']+10 and paid['hp']==base['hp'] and paid['money']==base['money'] and paid['paid'],paid
    assert torch(paid)['light'] and 0<torch(paid)['fuel']<torch(base)['fuel'] and lamps(paid)==lamps(base),paid
    after=call('light-state','road-light-after')
    print('Light',before,after,flush=True)
    assert after['AmbientLevel']==before['AmbientLevel'] and after['south']>before['south'],(before,after)
    snap('03-torch-lit')
    keep('LitAtRoad')
else:
    begin('fork-after-wick','fresh-fork-receipt')
    paid=json.loads((ROOT/'wick-paid.json').read_text())['data']['result']
    fresh=call('road-state','wick-after-continue')
    assert all(fresh[k]==paid[k] for k in ('hp','money','paid','tick','x','y')) and torch(fresh)==torch(paid) and lamps(fresh)==lamps(paid),fresh
    light=call('light-state','road-light-fresh')
    after=json.loads((ROOT/'road-light-after.json').read_text())['data']['result']
    assert light==after,(light,after)
    print('Fresh Continue retained',torch(fresh),lamps(fresh),flush=True)
