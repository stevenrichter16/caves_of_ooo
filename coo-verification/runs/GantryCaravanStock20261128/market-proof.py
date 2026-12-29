from caravan_helpers import *
from importlib.machinery import SourceFileLoader
media=SourceFileLoader('caravan_media',str(ROOT/'caravan-media.py')).load_module()

def shelf(label):
    data=call('consignment-view',label)
    salt=[row for row in data['rendered'] if row['blueprint']=='PaleSalt']
    key_view={k:data[k] for k in ('tick','generation','last','included','note')}
    print(label,key_view,salt,flush=True)
    return data,salt

def ordinary(view):
    return {(r['id'],r['blueprint']) for r in view['rendered'] if not r['special']}

def wait_exact(turns):
    while turns:
        size=min(12,turns)
        keys(*(['Period']*size))
        turns-=size

try:
    print('Open the same original shop at 2150',flush=True)
    visit_exchange('start-exchange')
    initial,salts=shelf('initial-closed-consignment')
    assert initial['tick']==2150 and initial['last']==2150 and initial['generation']==0 and not salts,initial
    back_out()
    earned=route()
    assert earned['tick']>=2950
    visit_exchange('early-opened-route')
    early,salts=shelf('open-before-due')
    due=initial['last']+1200
    assert early['tick']<due and early['last']==initial['last'] and not salts
    assert 'joins the next consignment' in early['note'] and ordinary(early)==ordinary(initial)
    media.snap('01-import-waiting')
    back_out()

    assert (due-early['tick'])%10==0
    wait_exact((due-early['tick'])//10-1)
    visit_exchange('one-turn-before')
    almost,salts=shelf('one-turn-before-due')
    assert almost['tick']==due-10 and not salts
    back_out()
    wait_exact(1)
    visit_exchange('normal-due-shelf')
    day,salts=shelf('first-due-consignment')
    assert day['tick']==due and day['last']==due and day['generation']==1 and day['included']==True
    assert ordinary(day)==ordinary(initial) and len(salts)==1 and salts[0]['special']
    lot=salts[0]
    distance=lot['index']-day['cursor']
    if distance: keys(*([('DownArrow' if distance>0 else 'UpArrow')]*abs(distance)))
    media.snap('02-first-pale-salt')
    keys('Enter')
    confirm,_=shelf('quote-pale-salt')
    assert confirm['confirms'] and confirm['cursor']==lot['index']
    media.snap('03-exact-price')
    keys('Enter')
    after=call('trade-view','import-bought')
    assert after['drams']==day['purse']-lot['price'] and after['tick']==due,after
    assert any(g['id']==lot['id'] and g['bp']=='PaleSalt' and g['qty']==1 for g in after['pack']),after
    assert not any(g['id']==lot['id'] for g in after['stock']),after
    print('Paid for exact imported item',lot, 'at', after['drams'], 'remaining drams',flush=True)
    back_out()
    visit_exchange('reopen-after-purchase')
    reopened,salts=shelf('reopened-after-sale')
    assert reopened['last']==due and reopened['generation']==1 and not salts
    back_out()
    keep('BoughtImport')
finally:
    call('stop','market-proof-stop')
    await_ready(lambda s:not s['playing'] and s['root'] is None,45)
