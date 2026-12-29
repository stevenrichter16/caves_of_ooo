import json
from pathlib import Path
import sys

from helpers import ROOT, archive, await_ready, call, choose, enter_game, keys, snap, stop

START = json.loads((ROOT.with_name('RouteJournal20261129') / 'archives/NamedWestBankRoute/receipt.json').read_text())
ZONE = 'Overworld.3.6.0'
COURIER = 'morrowfast-owner:west-bank-courier'
COUNTER = 'morrowfast-west-bank-produce'
SEND = 'WestBankProduceSend:'
RETURN = 'WestBankProduceReclaim:'
SALE = 'WestBankProduceSell:'
DIRECTIONS = {(0,-1):'UpArrow', (0,1):'DownArrow', (1,0):'RightArrow', (-1,0):'LeftArrow',
              (-1,-1):'Y', (1,-1):'U', (-1,1):'B', (1,1):'N'}

def resume(source, label):
    enter_game(Path(source['archive']), source['files'], ZONE, label)

def state(label):
    return call('courier-state', label)

def target(direction, identity, label):
    keys('C', direction)
    menu = call('world-actions', label)
    if not menu['picker'] and menu['target'] != identity and any(row['Command']=='PickCell' for row in menu['rows']):
        choose('<< everything here')
        menu = call('world-actions', label+'-targets')
    if menu['picker']:
        row=next(r for r in menu['rows'] if r['Command']=='PickTarget:'+identity)
        choose(row['display'])
        menu=call('world-actions', label+'-exact')
    assert menu['open'] and menu['target']==identity,menu
    return menu

def offer(menu, prefix):
    row=next(r for r in menu['rows'] if r['Command'].startswith(prefix))
    choose(row['display'])
    return row

def book(label):
    resume(START,label)
    start=state(label+'-start')
    assert (start['x'],start['y'],start['tick'],start['purse'])==(21,14,1010,50),start
    assert (start['cx'],start['cy'])==(16,14) and start['couriers']==1 and start['registration'],start
    assert start['Budget']==8 and not start['pending'] and [i['count'] for i in start['playerPack']]==[2,1],start
    keys('LeftArrow','LeftArrow','LeftArrow','B')
    approach=state(label+'-approach')
    assert (approach['x'],approach['y'])==(17,15),approach
    menu=target('Y',COURIER,label+'-offer')
    if label=='delivery': snap('01-send-one-hearthbulb')
    row=offer(menu,SEND)
    booked=state(label+'-booked')
    assert booked['pending']['id'] not in [i['id'] for i in start['playerPack']],booked
    assert booked['pending']['count']==1 and booked['pending']['owner']==COURIER and booked['pendingSeller']==booked['player'],booked
    assert not booked['received'] and not booked['stock'] and booked['Budget']==8 and booked['purse']==50,booked
    assert booked['carrierPack']==[booked['pending']],booked
    assert [i['count'] for i in booked['playerPack']]==[1,1],booked
    return booked

def delivery():
    booked=book('delivery')
    keys('RightArrow','RightArrow','RightArrow','U','Period','Period')
    hold=state('02-blocked')
    assert (hold['x'],hold['y'])==(21,14) and (hold['cx'],hold['cy'])!=(21,14),hold
    assert hold['Budget']==8 and hold['purse']==50 and hold['pending']==booked['pending'],hold
    assert 'waiting' in hold['Note'] and not hold['stock'],hold
    menu=target('RightArrow',COUNTER,'02-blocked-counter-menu')
    assert not any(r['Command'].startswith(SALE) for r in menu['rows']),menu
    snap('02-blocked-counter')
    keys('Escape','F5')
    archive_hold=archive('BlockedDispatch','delivery-fork.json',hold['tick'])
    stop('delivery')
    resume(archive_hold,'blocked-continue')
    fresh=state('03-blocked-fresh')
    assert hold==fresh,fresh
    keys('UpArrow','Period','Period','Period')
    delivered=state('04-delivered')
    assert delivered['purse']==58 and delivered['Budget']==0 and not delivered['pending'],delivered
    assert delivered['received']['id']==hold['pending']['id'] and delivered['received']['owner']==COUNTER,delivered
    assert delivered['stock']==[delivered['received']] and delivered['playerPack']==hold['playerPack'],delivered
    assert delivered['paidSeller']==hold['player'] and not delivered['carrierPack'],delivered
    menu=target('N',COUNTER,'04-filled-counter-menu')
    assert not any(r['Command'].startswith(SALE) for r in menu['rows']),menu
    snap('03-paid-and-filled')
    keys('Escape','F5')
    archive_done=archive('PaidDispatch','blocked-continue-fork.json',delivered['tick'])
    stop('blocked-continue')
    resume(archive_done,'paid-continue')
    final=state('05-paid-fresh')
    assert final==delivered,final
    keys('Period','Period')
    steady=state('06-paid-recheck')
    assert steady['stock']==final['stock'] and steady['purse']==58 and steady['Budget']==0,steady
    stop('paid-continue')

def reclaim():
    booked=book('reclaim')
    menu=target(DIRECTIONS[(booked['cx']-booked['x'],booked['cy']-booked['y'])],COURIER,'reclaim-offer')
    offer(menu,RETURN)
    returned=state('reclaim-returned')
    assert not returned['pending'] and not returned['received'] and returned['Budget']==8 and returned['purse']==50,returned
    assert not returned['carrierPack'] and [i['id'] for i in returned['playerPack'] if i['id']==booked['pending']['id']],returned
    assert sum(i['count'] for i in returned['playerPack'] if i['blueprint']=='Hearthbulb')==2,returned
    stop('reclaim')

if __name__=='__main__':
    ensure=call('final-environment','environment-before')
    results=[]
    for name in (sys.argv[1:] or ['delivery','reclaim']):
        try:
            {'delivery':delivery,'reclaim':reclaim}[name]()
            print(name,'passed in GameBootstrap',flush=True)
        except Exception:
            import traceback
            traceback.print_exc()
            results.append(name)
        finally:
            stop('cleanup-'+name)
    after=call('final-environment','environment-after')
    assert ensure==after,(ensure,after)
    if results: raise SystemExit('Unverified: '+', '.join(results))
