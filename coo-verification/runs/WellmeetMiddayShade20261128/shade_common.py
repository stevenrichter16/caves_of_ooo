from play_helpers import *
from caravan_helpers import *
import importlib
media=importlib.import_module('caravan-media')
TRADE_ID='traveller:65:Overworld.19.14.0'

def state(label):
    full=call('actors-and-cover',label)
    merchant=next(row for row in full['creatures'] if row['id']==TRADE_ID)
    player=next(row for row in full['creatures'] if row['bp']=='Player')
    assert merchant['hp']==20 and player['hp']==38,(merchant,player)
    assert 'ParchedEffect' not in (merchant['effects'] or [])
    return full,merchant,player

def select_item(query):
    keys('I')
    current=call('inventory-state')
    if current['panel']==0: keys('Tab')
    keys('Slash',*query.upper(),'Enter','Enter')
    return call('inventory-state')

def contact(full,owner):
    return {'id':owner['id'],'merchantX':owner['x'],'merchantY':owner['y'],'x':full['player']['x'],'y':full['player']['y']}

