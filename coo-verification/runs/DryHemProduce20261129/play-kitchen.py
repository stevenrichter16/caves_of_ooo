import json
from pathlib import Path
import sys

from helpers import ROOT, archive, call, choose, enter_game, keys, snap, stop

TOWN='Overworld.3.6.0'
SOURCE=ROOT.with_name('WestBankSavedWalk20261129')/'archives/Paid/receipt.json'
NELL='morrowfast-owner:allotment-courier'
STOVE='morrowfast-owner:guest-warming-stove'
DOOR='morrowfast-owner:guesthouse-door'
ORDER='morrowfast-west-bank-produce'

def resume(checkpoint,label):
    enter_game(Path(checkpoint['archive']),checkpoint['files'],TOWN,label)

def state(label):
    a=call('kitchen-state',label)
    a.update(raw=a['received'],dish=a['KitchenDish'],note=a['KitchenNote'],
        stock=a['counterStock'],runnerPack=a['nell']['pack'],nx=a['nell']['x'],ny=a['nell']['y'],
        farra=a['farraMarkers'],cold=a['ColdResistance'])
    return a

def target(direction, identity, label):
    keys('C',direction)
    menu=call('world-actions',label)
    if not menu['picker'] and menu['target']!=identity and any(row['Command']=='PickCell' for row in menu['rows']):
        choose('<< everything here')
        menu=call('world-actions',label+'-list')
    if menu['picker']:
        row=next(r for r in menu['rows'] if r['Command']=='PickTarget:'+identity)
        choose(row['display'])
        menu=call('world-actions',label+'-exact')
    assert menu['target']==identity and menu['open'],menu
    return menu

def select(menu,prefix):
    row=next(row for row in menu['rows'] if row['Command'].startswith(prefix) and not row['IsDisabled'])
    choose(row['display'])
    return row

def wait_for(predicate,label,n=8):
    for _ in range(n):
        current=state(label)
        if predicate(current): return current
        keys('Period','Period','Period')
    raise RuntimeError((label,current))

def kitchen():
    start=json.loads(SOURCE.read_text())
    resume(start,'paid-start')
    original=state('00-paid-start')
    assert (original['x'],original['y'],original['tick'],original['purse'])==(21,13,2080,58),original
    assert original['raw']['owner']==ORDER and not original['DoorOpen'] and not original['dish'],original
    menu=target('DownArrow',NELL,'01-kitchen-job')
    snap('01-send-to-the-warming-stove')
    select(menu,'WestBankKitchen:False:')
    held=wait_for(lambda s:s['raw']['owner']==NELL and s['note'] and 'door' in s['note'],'02-waiting-raw')
    assert held['raw']['id']==original['raw']['id'] and held['purse']==58 and not held['dish'],held
    menu=target('N',ORDER,'02-closed-door-menu')
    assert any('door' in line for line in menu['status']),menu
    snap('02-holding-at-the-closed-door')
    keys('Escape','F5')
    checked=archive('HeldForDoor','paid-start-fork.json',held['tick'])
    stop('held-branch')
    resume(checked,'held-resume')
    reopened=state('03-held-continue')
    assert held==reopened,(held,reopened)

    keys('RightArrow','DownArrow')
    keys(*['RightArrow']*10)
    doorstep=state('04-doorstep')
    assert (doorstep['x'],doorstep['y'])==(32,14) and not doorstep['DoorOpen'],doorstep
    door=target('UpArrow',DOOR,'04-door-menu')
    select(door,'OpenMorrowfastDoor')
    keys(*['UpArrow']*4)
    inside=state('05-inside')
    assert (inside['x'],inside['y'])==(32,10) and inside['DoorOpen'],inside
    served=wait_for(lambda s:s['dish'] and s['dish']['owner']==STOVE,'06-roasted',14)
    assert served['dish']['blueprint']=='RoastedHearthbulb',served
    assert served['raw']['id']==original['raw']['id'] and served['raw']['owner'] is None,served
    assert not served['stock'] and not served['runnerPack'] and served['playerPack']==original['playerPack'],served
    assert (served['nx'],served['ny'])==(33,11) and served['purse']==58,served
    assert served['farra']==original['farra'],served
    menu=target('RightArrow',STOVE,'06-served-menu')
    snap('03-ready-guest-serving')
    keys('Escape','F5')
    plated=archive('RoastedAtStove','held-resume-fork.json',served['tick'])
    stop('roasted-branch')
    resume(plated,'served-resume')
    continuing=state('07-serving-continue')
    assert continuing==served,(continuing,served)
    menu=target('RightArrow',STOVE,'07-take-menu')
    select(menu,'WestBankTakeGuestServing:')
    taken=state('08-taken')
    assert taken['dish']['id']==served['dish']['id'] and taken['dish']['owner']==taken['player'],taken
    assert taken['purse']==58 and not taken['stoveStock'],taken

    keys('I')
    r=call('action-popup')
    if r['panel']==0: keys('Tab')
    keys('Slash','R','O','A','S','T','E','D','Enter','Enter')
    meal=call('action-popup','08-cooked-pack')
    assert meal['subject']==taken['dish']['id'],meal
    if meal['cursor']:
        keys(*['UpArrow']*meal['cursor'])
    meal=call('action-popup')
    row=next(i for i,a in enumerate(meal['actions']) if 'Command=Eat' in a)
    change=row-meal['cursor']
    if change: keys(*(['DownArrow' if change>0 else 'UpArrow']*abs(change)))
    snap('04-ordinary-meal-action')
    keys('Enter')
    eaten=state('09-eaten')
    assert eaten['cold']==taken['cold']+20 and eaten['hp']>taken['hp'],eaten
    assert eaten['purse']==58 and not any(p['id']==taken['dish']['id'] for p in eaten['playerPack']),eaten
    for _ in range(5):
        if call('world-actions')['mode']=='Normal': break
        keys('Escape')
    keys('F5')
    used=archive('Eaten','served-resume-fork.json',eaten['tick'])
    stop('eaten-branch')
    resume(used,'eaten-resume')
    final=state('10-eaten-continue')
    assert final==eaten,(final,eaten)
    stop('done')

if __name__=='__main__':
    first=call('final-environment','environment-before')
    try:
        kitchen()
        print('Dry Hem loop verified in ordinary GameBootstrap',flush=True)
    finally:
        stop('final-cleanup')
        after=call('final-environment','environment-after')
        assert first==after,(first,after)
