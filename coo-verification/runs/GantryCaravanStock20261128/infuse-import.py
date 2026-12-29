from caravan_helpers import *
from importlib.machinery import SourceFileLoader
media=SourceFileLoader('caravan_media',str(ROOT/'caravan-media.py')).load_module()

def search(term):
    keys('I')
    stage=call('inventory-state')
    if stage['panel']==0: keys('Tab')
    keys('Slash',*term.upper(),'Enter')

try:
    purchase=call('import-loadout','bought-fresh-continue')
    original=json.loads((ROOT/'import-bought.json').read_text())['data']['result']
    acquired=next(i for i in original['pack'] if i['bp']=='PaleSalt')
    assert purchase['salt']==[{'ID':acquired['id'],'count':1}] and purchase['dagger']=='2703',purchase
    assert purchase['purse']==original['drams'] and purchase['turn']==original['tick']
    visit_exchange('same-day-return-after-continue')
    saved_shelf=call('consignment-view','bought-fresh-no-replenish')
    assert not any(r['blueprint']=='PaleSalt' for r in saved_shelf['rendered'])
    assert saved_shelf['last']==purchase['turn']
    back_out()
    keys('LeftShift+Comma')
    start=call('current-travel','to-world-map')
    assert start['zone']=='WorldMap',start
    assert (start['worldX'],start['worldY'])==(7,8),start
    keys('LeftArrow','UpArrow','UpArrow')
    target=call('current-travel','cinderhold-on-map')
    assert target['zone']=='WorldMap' and (target['worldX'],target['worldY'])==(6,6),target
    keys('LeftShift+Period')
    local=call('current-travel','cinderhold-arrival')
    print('Arrived Cinderhold',local,flush=True)
    assert local['zone']=='Overworld.6.6.0',local
    for _ in range(10):
        guide=call('forge-route')
        if guide['near']: break
        assert guide['forge'] and guide['steps'] and guide['hp']>=12,guide
        keys(*[moves[tuple(pair)] for pair in guide['steps'][:8]])
    else: raise RuntimeError('Normal walking did not reach the public forge')
    print('Reached public forge',guide,flush=True)

    if call('import-loadout')['active']:
        keys('I')
        gear=call('gear','exact-equipped-dagger')
        if gear['panel']==1:
            keys('LeftArrow')
            gear=call('gear')
        assert gear['panel']==0,gear
        index=next(s['index'] for s in gear['slots'] if s['id']=='2703')
        delta=index-gear['cursor']
        if delta: keys(*([('DownArrow' if delta>0 else 'UpArrow')]*abs(delta)))
        keys('E')
        back_out()
    unworked=call('import-loadout','before-infusion')
    assert unworked['dagger']=='2703' and not unworked['active'] and unworked['tier'] is None
    search('pale')
    keys('Enter')
    rows=call('inventory-state','salt-infusion-menu')
    choice=next(i for i,r in enumerate(rows['actions']) if 'Command=InfuseMineral|2703 ' in r)
    keys(chr(ord('A')+choice))
    back_out()
    made=call('import-loadout','infused-bought-salt')
    assert not made['salt'] and made['dagger']=='2703' and made['turn']==unworked['turn']+10,made
    assert (made['tier'],made['damage'],made['kind'])==(2,4,'Undead'),made
    print('Ordinary infusion used exact purchased salt',made,flush=True)
    search('dagger')
    keys('F1')
    reader=call('reader-full','pale-salt-dagger-reader')
    effect=' '.join(s['Text'] for s in reader['sections'])
    assert reader['blueprint']=='Dagger' and '+4' in effect and 'Undead' in effect,reader
    media.snap('04-purchased-salt-on-dagger')
    back_out()
    keep('InfusedImport')
finally:
    call('stop','forge-use-stop')
    await_ready(lambda s:not s['playing'] and s['root'] is None,45)
