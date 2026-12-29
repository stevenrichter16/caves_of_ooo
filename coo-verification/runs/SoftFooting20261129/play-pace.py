"""Replay the same earned Gleaners parcel with a matched actual outfit action."""
import hashlib
import json
from pathlib import Path
import sys
from helpers import archive, enter_game, keys, snap, stop
from play_helpers import ROOT, await_ready, call

SOURCE=json.loads((ROOT/'source-pin.json').read_text())
ZONE='Overworld.11.10.0'
DIRECTIONS={(-1,0):'LeftArrow',(1,0):'RightArrow',(0,-1):'UpArrow',(0,1):'DownArrow',
            (-1,-1):'Y',(1,-1):'U',(-1,1):'B',(1,1):'N',(0,0):'Period'}

def persist(name,value):
    (ROOT/f'{name}.json').write_text(json.dumps(value,indent=2)+'\n')

def state(label=None):
    return call('pace-state',label)

def menu(label=None):
    return call('world-actions',label)

def cursor_to(screen,predicate):
    matched=[(i,r) for i,r in enumerate(screen['rows']) if predicate(r) and not r['IsDisabled']]
    assert len(matched)==1,(screen,matched)
    i,row=matched[0]
    delta=i-screen['cursor']
    if delta:
        keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
    highlighted=menu()
    assert highlighted['selected']==row['display'],(row,highlighted)
    return row

def close():
    for _ in range(5):
        if menu()['mode']=='Normal': return
        keys('Escape')
    raise RuntimeError('Could not close interaction')

def world_menu(to,owner=None,force_picker=False):
    close()
    here=state()['player']
    delta=tuple(y-x for x,y in zip(here,to))
    assert delta in DIRECTIONS,(here,to)
    keys('C',DIRECTIONS[delta])
    result=menu()
    assert result['open'], result
    if owner is None or (result['target']==owner and not force_picker): return result
    if not result['picker']:
        cursor_to(result,lambda r:r['Command']=='PickCell')
        keys('Enter')
        result=menu()
    cursor_to(result,lambda r:r['Command']==f'PickTarget:{owner}')
    keys('Enter')
    result=menu()
    assert result['target']==owner,result
    return result

def fixed_custody(original,current):
    for key in ('worker','Box','cargo','shelf','workerHp'):
        assert original[key]==current[key],(key,original,current)

def replay(label):
    fitted=label=='fitted'
    enter_game(Path(SOURCE['archive']),SOURCE['files'],ZONE,label)
    original=state(label+'-before')
    assert original['tick']==1020 and original['phase']=='Open' and original['speed']==100 and original['playerSpeed']==100,original
    assert original['purse']==50 and original['Box']=='2694' and len(original['cargo'])==1 and original['workerHp']==28,original
    supplied=call('supply-boots',label+'-supplied-boots')
    # Both branches receive the same authored boots. Normal Interact transfers
    # them in one branch and an ordinary wait matches that action in the other.
    if fitted:
        offer=world_menu(original['porter'],original['worker'])
        if any(r['display'].startswith('outfit worker') and not r['IsDisabled'] for r in offer['rows']):
            cursor_to(offer,lambda r:r['display'].startswith('outfit worker'))
            keys('Enter')
            offer=menu()
        row=cursor_to(offer,lambda r:r['Command'].startswith('OutfitLocalCarrier|'))
        assert 'Speed modifier -5' in row['Hint'],row
        persist(label+'-outfit-row',row)
        snap('01-fitting-boots')
        keys('Enter')
        close()
    else:
        keys('Period')
    ready=state(label+'-ready')
    assert ready['tick']==1030 and ready['phase']=='Open' and ready['speed']==(95 if fitted else 100),ready
    assert (any(r['ID']==supplied['ID'] for r in ready['gear']))==fitted,ready
    fixed_custody(original,ready)
    quote=world_menu(ready['marker'],ready['markerId'],force_picker=True)
    row=cursor_to(quote,lambda r:r['Command'].startswith('LocalPorterHire:'))
    assert '7 drams' in row['display'] and ('walk about 27 turns' in row['display'])==fitted,row
    assert '25 steps' in row['Hint'] and 'One dram at pickup. Rest paid or refunded.' in row['Hint'],row
    persist(label+'-quote-row',row)
    snap(('03' if fitted else '02')+'-'+label+'-quote')
    keys('Enter')
    close()
    booked=state(label+'-booked')
    fixed_custody(original,booked)
    assert booked['phase'] in ('Booked','Carrying') and booked['Fare']==7 and booked['purse']==43,booked
    if booked['player']==[29,19]: keys('LeftArrow')
    carrying=state(label+'-early-carry')
    fixed_custody(original,carrying)
    assert carrying['phase']=='Carrying' and carrying['held']==carrying['worker'] and carrying['pay']==1,carrying
    if fitted:
        keys('F5')
        saved=archive('FittedCarrying',label+'-fork.json',carrying['tick'])
        stop('fitted-restart')
        enter_game(Path(saved['archive']),saved['files'],ZONE,'fitted-return')
        fresh=state('fitted-fresh-continue')
        for field in ('tick','phase','held','gear','Box','cargo','speed','purse','pay','route','porter','energy'):
            assert fresh[field]==carrying[field],(field,carrying,fresh)
        snap('04-fitted-fresh-continue')
    current=carrying
    while current['phase']=='Carrying' and current['tick']<1450:
        # Read each waiting turn near handover. Farther out the checks are batched.
        count=min(6,max(1,len(current['route'] or [])-2))
        keys(*(['Period']*count))
        current=state()
    assert current['phase']=='Delivered' and current['held']==current['shelf'] and current['shelfContents']==[current['Box']],current
    fixed_custody(original,current)
    assert current['pay']==7 and current['purse']==43,current
    persist(label+'-delivery',current)
    print(label, 'delivered',current['tick'], 'with walk length',len(ready['route']),flush=True)
    if fitted: snap('05-fitted-delivery')
    return ready,booked,carrying,current

def normal_files():
    support=Path.home()/'Library/Application Support'
    return {str(p):hashlib.sha256(p.read_bytes()).hexdigest()
            for root in ('DefaultCompany/caves-of-ooo','com.DefaultCompany.2D-URP') for p in (support/root).rglob('Quick.*') if p.is_file()}

def main():
    before=call('final-environment','play-before')
    assert not before['playing'] and before['saveRoot'] is None,before
    normal=normal_files()
    try:
        for tag in sys.argv[1:] or ('control','fitted'):
            try: replay(tag)
            finally: stop(tag+'-cleanup')
    finally:
        after=call('final-environment','play-after')
        assert before==after,(before,after)
        current=normal_files()
        assert current==normal
        persist('normal-saves',{'count':len(normal),'changed':[]})
    print('Accepted native comparison and stopped private Editor.',flush=True)

if __name__=='__main__':main()
