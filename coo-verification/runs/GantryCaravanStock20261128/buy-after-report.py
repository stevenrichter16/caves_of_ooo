from caravan_helpers import *
from importlib.machinery import SourceFileLoader
media=SourceFileLoader('caravan_media',str(ROOT/'caravan-media.py')).load_module()

def shelf(label):
    data=call('consignment-view',label)
    return data,[row for row in data['rendered'] if row['blueprint']=='PaleSalt']

try:
    before=call('import-loadout','before-earned-reward')
    assert before['purse']==31 and not before['salt'] and call('read-fact')['open'],before
    at=approach('registrar-route')
    use(at,'Chat')
    reply("it's done: the sixth crate")
    reply("glad to help")
    back_out()
    reward=call('import-loadout','earned-manifest-reward')
    assert reward['purse']==before['purse']+10,reward
    print('Collected the ordinary manifest reward',reward['purse'],flush=True)
    visit_exchange('open-route-after-report')
    day,salts=shelf('purchase-eligible-import')
    assert len(salts)==1 and salts[0]['special'] and day['included'] and day['last']==day['tick']
    initial=json.loads((ROOT/'initial-closed-consignment.json').read_text())['data']['result']
    assert {(r['id'],r['blueprint']) for r in initial['rendered']} == {(r['id'],r['blueprint']) for r in day['rendered'] if not r['special']}
    lot=salts[0]
    assert 0 < lot['price'] <= day['purse'],(lot,day['purse'])
    delta=lot['index']-day['cursor']
    if delta: keys(*([('DownArrow' if delta>0 else 'UpArrow')]*abs(delta)))
    keys('Enter')
    confirm,_=shelf('quote-pale-salt')
    assert confirm['confirms'] and confirm['cursor']==lot['index'],confirm
    media.snap('03-paid-quote')
    keys('Enter')
    after=call('trade-view','import-bought')
    assert after['drams']==day['purse']-lot['price'] and after['tick']==day['tick'],after
    assert any(g['id']==lot['id'] and g['bp']=='PaleSalt' and g['qty']==1 for g in after['pack']),after
    assert not any(g['id']==lot['id'] for g in after['stock']),after
    print('Bought exact imported item',lot,'purse',after['drams'],flush=True)
    back_out()
    visit_exchange('reopen-after-purchase')
    reopened,salts=shelf('reopened-after-sale')
    assert reopened['last']==day['tick'] and reopened['generation']==day['generation'] and not salts,reopened
    back_out()
    keep('BoughtImport')
finally:
    call('stop','market-reward-proof-stop')
    await_ready(lambda s:not s['playing'] and s['root'] is None,45)
