from caravan_helpers import *
from walk import walk
from caravan_media import snap

moves={(0,-1):'UpArrow',(0,1):'DownArrow',(-1,0):'LeftArrow',(1,0):'RightArrow',(-1,1):'B',(1,1):'N',(-1,-1):'Y',(1,-1):'U'}

def select(view, command):
    steps=0
    row=next(r for r in view['rows'] if r['Command']==command and not r['IsDisabled'])
    while view['selected']!=row['Display']:
        names=[e['Display'] for e in view['rows']]
        keys('DownArrow' if names.index(view['selected'])<names.index(row['Display']) else 'UpArrow')
        view=call('world-actions');steps+=1
        assert steps<=len(names)
    keys('Enter')

def buy(blueprint, vendor_name=None):
    for _ in range(4):
        s=call('shop-state')
        vendor=next(e for e in s['merchants'] if (vendor_name is None or vendor_name in e['name']) and any(o['BlueprintName']==blueprint for o in e['items']))
        d=(vendor['X']-s['X'],vendor['Y']-s['Y'])
        if d in moves: break
        at=min(vendor['stops'],key=lambda stop:abs(s['X']-stop['X'])+abs(s['Y']-stop['Y']))
        walk(at['X'],at['Y'],'approach-'+blueprint)
    else: raise RuntimeError(('merchant unreachable',vendor,s))
    keys('C',moves[d]);view=call('world-actions',blueprint+'-contact')
    if not any(r['Command']=='Chat' for r in view['rows']):
        choice='PickTarget:'+vendor['ID']
        if not any(r['Command']==choice for r in view['rows']):
            select(view,'PickCell');view=call('world-actions')
        select(view,choice);view=call('world-actions')
    select(view,'Chat');message=call('dialogue',blueprint+'-dialogue')
    choices=message['choices'];print(vendor['name'],choices,flush=True)
    i=next(i for i,r in enumerate(choices) if 'trade' in r.lower())
    keys('abcdefghilmnopqrstuvwxyz'[i].upper()); panel=call('shop-panel',blueprint+'-on-shelf')
    lot=next(row for row in panel['rendered'] if row['blueprint']==blueprint)
    print(blueprint,lot,panel['purse'],flush=True)
    if lot['price']>panel['purse']:
        back_out();return None
    steps=lot['index']-panel['cursor']
    if steps: keys(*(['DownArrow' if steps>0 else 'UpArrow']*abs(steps)))
    keys('Enter');view=call('shop-panel',blueprint+'-quote')
    assert view['confirms'] and view['cursor']==lot['index'],view
    if blueprint=='HandSieve':snap('01-bought-sieve')
    keys('Enter');after=call('trade-view',blueprint+'-bought')
    assert after['drams']==panel['purse']-lot['price'] and any(i['id']==lot['id'] for i in after['pack']),after
    back_out();return lot['id']

if __name__=='__main__':
    sieve=buy('HandSieve','Orrit');assert sieve
    print('Owned sieve',sieve,flush=True)
    flask=buy('LiquidFlask','Sella')
    print('Sella flask',flask,flush=True)
    keep('MorrowfastBoughtTools')
