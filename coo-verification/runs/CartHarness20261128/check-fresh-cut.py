from cart_helpers import *
after=json.loads((ROOT/'leather-binding-made.json').read_text())['data']['result']
fresh=state('fresh-binding-continue')
try:
    for k in ('zone','x','y','tick','hp','drams','pack','worn'):
        assert fresh[k]==after[k],k
    assert sorted(fresh['wayGoods'],key=lambda e:e['ID'])==sorted(after['wayGoods'],key=lambda e:e['ID'])
    assert owned_cart(fresh)['cut'] and not owned_cart(fresh)['charred'] and owned_cart(fresh)['hp']==12
    print('Matched the binding, player and original goods by exact IDs after Continue.',flush=True)
finally:
    stop('salvage-fresh')
