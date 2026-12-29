from market_compare import state, start, stop, open_trade
from work import *
from pathlib import Path
import hashlib
import json


def prior(name):
    return json.loads((ROOT/(name+'.json')).read_text())['data']['result']


def marked_sums(sale):
    return {bp:sum(t['units'] for t in sale['buyerStock'] if t['BlueprintName']==bp) for bp in ('FireClay','FrogOil')}


def test_one(branch):
    original=(ROOT/('fork-'+branch+'-baked.cs')).read_text()
    checkpoint=original.replace('/archives/'+branch+'Baked/','/archives/'+branch+'BuyerSales/')
    receipt=branch+'-sales-fresh-fork'
    (ROOT/(receipt+'.cs')).write_text(checkpoint)
    start(receipt,receipt,'Overworld.15.6.0')
    expected=prior(branch+'-market-final')
    observed=state(branch+'-sales-fresh-player')
    for name in ('x','y','tick','hp','drams','zone','actor','weight'):
        assert expected[name]==observed[name],(name,expected,observed)
    assert not any(o['BlueprintName'] in ('FireClay','FrogOil') and o['held']==observed['actor'] for o in observed['objects'])
    sales=prior('quiet-clay-confirm-paid' if branch=='quiet' else 'covered-oil-confirm-2-paid')
    shoppers=call('local-buyers',branch+'-sales-fresh-scout')
    elder=next(e for e in shoppers['shoppers'] if e['ID']==sales['buyerId'])
    replay=open_trade(branch+'-fresh',elder)
    for name in ('buyerId','buyerPurse','buyerStock','drams','pack','tick','hp'):
        assert replay[name]==sales[name],(name,replay,sales)
    back_out()
    if branch=='covered':
        target=Path(prior(receipt)['target'])/'Quick.sav.gz'
        old=hashlib.sha256(target.read_bytes()).hexdigest()
        keys('LeftShift+Comma')
        atlas=state('covered-verified-transition-atlas')
        assert (atlas['x'],atlas['y'],atlas['zone'])==(45,9,'WorldMap'),atlas
        keys('LeftShift+Period')
        after=state('covered-verified-transition-return')
        assert after['zone']=='Overworld.15.6.0' and after['drams']==observed['drams'],after
        for _ in range(15):
            digest=hashlib.sha256(target.read_bytes()).hexdigest()
            if digest!=old:
                break
            time.sleep(.2)
        assert digest!=old, 'The ordinary return did not autosave to the private run'
        (ROOT/'covered-verified-transition-autosave.json').write_text(json.dumps({'before':old,'after':digest,'readTick':after['tick'],'game':target.parent.name},indent=2)+'\n')
    print(branch,'fresh confirmed buyer purse',replay['buyerPurse'],'inventory',marked_sums(replay),'player',replay['drams'],flush=True)


if __name__=='__main__':
    for branch in (sys.argv[1:] or ['quiet','covered']):
        try: test_one(branch)
        finally: stop()
