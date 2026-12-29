from play_helpers import *
from caravan_helpers import back_out
from caravan_media import snap
def movement(delta):
    if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
def drop(id):
    keys('I','Tab','U')
    v=call('tool-popup')
    assert v['panel']==6
    movement(next(row['index'] for row in v['rows'] if row['id']==id)-v['cursor'])
    keys('Enter')
    v=call('tool-popup','drop-selection-'+id)
    assert v['owner']==id
    movement(next(row['i'] for row in v['actions'] if row['command']=='drop')-v['popupIndex'])
    v=call('tool-popup')
    assert next(x['command'] for x in v['actions'] if x['i']==v['popupIndex'])=='drop'
    keys('Enter')
    for _ in range(4):
        if call('active-ledgers')['mode']=='Normal': break
        keys('Escape')
drop('2144')
drop('2135')
keys('G')
s=call('active-ledgers','pickup-open')
view=next(v for v in s['canvases'] if v['name']=='PickupLedger')
assert s['tick']==3620 and any('scraper' in x.lower() for x in view['labels'])
snap('05-pickup')
keys('F1')
s=call('active-ledgers','pickup-reader-open')
assert any(v['name']=='AnnouncementLedger' for v in s['canvases']) and not any(v['name']=='PickupLedger' for v in s['canvases'])
keys('Escape')
s=call('active-ledgers','pickup-restored')
assert any(v['name']=='PickupLedger' for v in s['canvases'])
keys('Tab')
s=call('active-ledgers','pickup-closed')
assert s['mode']=='Normal' and s['tick']==3620
print('Both exact items staged by ordinary Drop. Pickup reader and Take all visited.', flush=True)
