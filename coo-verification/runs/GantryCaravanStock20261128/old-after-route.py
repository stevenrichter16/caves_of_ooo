from caravan_helpers import *
try:
    assert call('read-fact')['open']
    trade=visit_exchange('old-open-exchange-shelf')
    assert not any(g['bp']=='PaleSalt' for g in trade['stock']),trade
    print('Opened caravan currently carries no new salt',trade['tick'],
          len(trade['stock']),trade['vendor']['name'],flush=True)
    back_out()
finally:
    call('stop','old-open-exchange-stop')
    await_ready(lambda s:not s['playing'] and s['root'] is None,45)
