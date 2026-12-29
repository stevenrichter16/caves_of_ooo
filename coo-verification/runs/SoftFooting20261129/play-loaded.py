import json, runpy, hashlib, shutil, sys, time
from pathlib import Path
from helpers import enter_game, keys, snap, stop
from play_helpers import ROOT, call

pace=runpy.run_path("play-pace.py")
source=pace['SOURCE']
zone=pace['ZONE']
state=pace['state']
select=pace['cursor_to']
world_menu=pace['world_menu']
close=pace['close']
fixed=pace['fixed_custody']
persist=pace['persist']

def step(label):
    result=state(label)
    print(label, result['tick'], result['phase'], result['porter'], result['energy'],flush=True)
    return result

def run(label):
    enter_game(Path(source['archive']),source['files'],zone,label)
    original=step(label+'-before')
    assert original['tick']==1020 and original['phase']=='Open',original
    soft=label=='soft'
    if soft:
        placed=call("supply-soft-ground",label+"-supplied")
        expected=sum(p['Explored'] and p['IsVisible'] for p in placed)
    else:
        expected=0
    keys('Period')
    ready=step(label+'-ready')
    menu=world_menu(ready['marker'],ready['markerId'],force_picker=True)
    row=select(menu,lambda r:r['Command'].startswith('LocalPorterHire:'))
    assert '7 drams' in row['display'] and '25 steps' in row['Hint'],row
    if soft:
        expected=(25*2+expected+1)//2
        assert f'walk about {expected} turns' in row['display'],(expected,row)
        snap('02-porter-estimate-with-soft-ground')
    else:
        assert 'walk about' not in row['display'],row
    persist(label+'-quote',row)
    keys('Enter')
    close()
    booked=step(label+'-booked')
    fixed(original,booked)
    if booked['player']==[29,19]: keys('LeftArrow')
    carrying=step(label+'-carrying')
    assert carrying['phase']=='Carrying' and carrying['held']==carrying['worker'],carrying
    for i in range(3):
        keys('Period')
        carrying=step(label+f'-walk-{i+1}')
        if soft and carrying['energy']%1000==500:
            break
    if soft:
        assert carrying['energy']%1000==500,carrying
        keys('F5')
        receipt=json.loads((ROOT/f'{label}-fork.json').read_text())['data']['result']
        slot=Path(receipt['target'])
        for _ in range(50):
            if json.loads((slot/'Quick.json').read_text())['Turn']==carrying['tick']: break
            time.sleep(.15)
        else: raise RuntimeError('Private save failed')
        checkpoint=ROOT/'loaded-save'/slot.name
        checkpoint.mkdir(parents=True,exist_ok=True)
        names=('Quick.json','Quick.sav.gz','Quick.json.bak','Quick.sav.gz.bak')
        for name in names: shutil.copy2(slot/name,checkpoint/name)
        hashes={name:hashlib.sha256((checkpoint/name).read_bytes()).hexdigest() for name in names}
        stop('soft-restart')
        enter_game(checkpoint,hashes,zone,'soft-continued')
        fresh=step('soft-fresh-continue')
        for field in ('tick','phase','held','Box','cargo','speed','purse','pay','route','porter','energy'):
            assert fresh[field]==carrying[field],(field,carrying,fresh)

    current=carrying
    while current['phase']=='Carrying' and current['tick']<1440:
        count=min(6,max(1,len(current['route'] or [])-2))
        keys(*['Period']*count)
        current=state()
    assert current['phase']=='Delivered' and current['held']==current['shelf'],current
    assert current['pay']==7 and current['purse']==43 and current['shelfContents']==[current['Box']],current
    fixed(original,current)
    persist(label+'-delivery',current)
    print(label,'delivered at',current['tick'],flush=True)
    return current

before=call('final-environment','loaded-environment-before')
assert not before['playing'] and before['saveRoot'] is None,before
try:
    results=[]
    for label in sys.argv[1:] or ('firm','soft'):
        try: results.append(run(label))
        finally: stop(label+'-loaded')
    if len(results) == 2:
        assert results[1]['tick']>results[0]['tick'],results
finally:
    after=call('final-environment','loaded-environment-after')
    assert before==after,(before,after)
