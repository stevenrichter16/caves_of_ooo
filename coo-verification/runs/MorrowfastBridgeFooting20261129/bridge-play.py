import json
from pathlib import Path
from helpers import ROOT, call, choose, enter_game, keys, archive, snap, stop

START = json.loads((ROOT.with_name('RouteJournal20261129') / 'archives/NamedWestBankRoute/receipt.json').read_text())
ZONE = 'Overworld.3.6.0'

def open_save(source, label):
    enter_game(Path(source['archive']), source['files'], ZONE, label)

def state(label):
    return call('bridge-state', label)

def state_cargo(label):
    return call('cargo-state', label)

def intact():
    open_save(START, 'intact')
    bank = state('intact-bank')
    assert (bank['X'], bank['Y']) == (21,14)
    assert [(p['X'],p['Y']) for p in bank['route']] == [(22,14),(23,14),(24,14),(25,14),(26,14)], bank
    keys('RightArrow','RightArrow')
    deck = state('intact-deck')
    assert (deck['X'], deck['Y']) == (23,14) and not deck['wet'] and not deck['coat'] and 'bridge deck' in deck['grounding'],deck
    assert deck['pool']==bank['pool'] and deck['volume']==bank['volume']==120 and deck['pack']==bank['pack'], deck
    snap('01-intact-deck')
    keys('RightArrow','RightArrow','RightArrow')
    east = state('intact-east')
    assert (east['X'], east['Y']) == (26,14) and not east['wet'] and east['hp']==40 and east['pack']==bank['pack'],east
    stop('intact')

def removed():
    open_save(START, 'removal')
    keys('RightArrow','L','RightArrow','RightArrow','Enter')
    menu = call('world-actions','bridge-menu')
    if menu['picker']:
        row = next(r for r in menu['rows'] if r['Command']=='PickTarget:morrowfast-owner:western-footbridge')
        choose(row['display'])
        menu = call('world-actions','bridge-owner-menu')
    assert menu['target']=='morrowfast-owner:western-footbridge',menu
    choose('remove component')
    after = state('removed')
    if after['mode']=='LookMode':
        keys('Escape')
    keys('RightArrow')
    blocked = state('removed-blocked')
    assert (blocked['X'],blocked['Y'])==(22,14) and blocked['bridge'] is None and blocked['deckBlocks'] and not blocked['route'],blocked
    assert blocked['volume']==120 and blocked['pool']=='morrowfast-terrain:23:14' and blocked['pack']==after['pack'],blocked
    snap('03-removed-crossing')
    keys('F5')
    retained = archive('RemovedBridge', 'removal-fork.json', blocked['tick'])
    stop('removal')
    open_save(retained,'removed-continue')
    fresh = state('removed-fresh')
    assert fresh == blocked,fresh
    stop('removed-continue')

def carrier():
    open_save(START, 'cargo')
    fixture = call('fixture','cargo-fixture')
    initial = state_cargo('cargo-initial')
    keys('C','UpArrow')
    menu = call('world-actions','cargo-menu')
    if not menu['picker'] and not any(row['Command'].startswith('LocalPorterHire:') for row in menu['rows']):
        choose('<< everything here')
        menu = call('world-actions','cargo-targets')
    if menu['picker']:
        row = next(r for r in menu['rows'] if r['Command']=='PickTarget:'+fixture['board'])
        choose(row['display'])
    offers = call('world-actions','cargo-offer')
    offer = next(a for a in offers['rows'] if a['Command'].startswith('LocalPorterHire:'))
    choose(offer['display'])
    for i in range(10):
        transit = state_cargo(f'cargo-turn-{i}')
        if transit['stage']=='Carrying' and transit['X']==24:
            break
        keys('Period')
    assert transit['stage']=='Carrying' and (transit['X'],transit['Y'])==(24,14),transit
    assert transit['box']==fixture['box'] and transit['clay']==fixture['clay'] and transit['count']==2,transit
    assert transit['holder']==fixture['worker'] and not transit['wet'] and not transit['coat'],transit
    assert transit['escrow']==transit['Fare']-1 and transit['playerMoney']==initial['playerMoney']-transit['Fare'],transit
    snap('02-loaded-porter')
    keys('F5')
    archive_mid=archive('CargoAtBridge','cargo-fork.json',transit['tick'])
    stop('cargo')
    open_save(archive_mid,'cargo-continue')
    fresh = state_cargo('cargo-fresh')
    assert fresh==transit,fresh
    for i in range(9):
        finish=state_cargo(f'cargo-receipt-{i}')
        if finish['stage']=='Delivered': break
        keys('Period')
    assert finish['stage']=='Delivered' and finish['escrow']==0 and finish['receiving']==[fixture['box']],finish
    assert finish['clay']==fixture['clay'] and not finish['wet'] and finish['workerMoney']==transit['Fare'],finish
    stop('cargo-continue')

if __name__=='__main__':
    import sys
    choices = {'intact': intact, 'removed': removed, 'carrier': carrier}
    failures = []
    for name in (sys.argv[1:] or choices):
        try:
            choices[name]()
            print(name, 'passed via native key input', flush=True)
        except Exception as error:
            import traceback
            traceback.print_exc()
            failures.append(name)
        finally:
            stop('cleanup-' + name)
    call('final-environment','environment-after')
    if failures: raise SystemExit('Failed checks: ' + ', '.join(failures))
