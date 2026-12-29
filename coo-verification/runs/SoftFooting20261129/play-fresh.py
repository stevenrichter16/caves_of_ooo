import hashlib, json, shutil, time
from pathlib import Path
from helpers import enter_game, keys, snap, stop
from play_helpers import ROOT, await_ready, call

start=Path('/Users/steven/coo-verification/checkpoints/FrostSpringTrap20261127/BoughtTrap/c6079358f8fc4e4d83fd8416612932e3')
def hashes(path):
    return {name:hashlib.sha256((path/name).read_bytes()).hexdigest()
            for name in ('Quick.json','Quick.sav.gz','Quick.json.bak','Quick.sav.gz.bak')
            if (path/name).exists()}

def state(name):
    result=call('footing-view',name)
    summary={k:v for k,v in result.items() if k not in ('cells','root')}
    print(summary,flush=True)
    return result

try:
    await_ready(lambda s: not s['playing'] and not s['compiling'] and s['root'] is None,45)
    enter_game(start,hashes(start),'Overworld.17.5.0','fresh-site')
    keys('LeftShift+Comma')
    keys('DownArrow','DownArrow','LeftShift+Period')
    arrived=state('fresh-arrival')
    assert (arrived['x'],arrived['y'],arrived['zone'])==(40,12,'Overworld.17.7.0'),arrived
    assert arrived['soft']=='soft peat' and arrived['softCost']==500,arrived
    for n in (5,5,5):
        keys(*['RightArrow']*n)
    firm=state('fresh-firm-bank')
    assert 54 <= firm['x'] <= 59 and firm['y']==12,firm
    foot_x=firm['x']
    keys('UpArrow')
    board=state('fresh-duckboard')
    assert (board['x'],board['y'])==(foot_x,11) and board['turn']-firm['turn']==10,board
    keys('DownArrow')
    approach=state('fresh-approach')
    reader=json.loads((ROOT/'peat-examine.json').read_text())['data']['result']
    assert reader['IsOpen'] and reader['title']=='soft peat'
    assert 'crossing takes longer' in ' '.join(reader['lines']).lower(),reader
    keys('DownArrow')
    soft=state('fresh-soft-step')
    assert (soft['x'],soft['y'])==(foot_x,13) and soft['underfoot']=='soft peat',soft
    assert soft['turn']-approach['turn']==15 and soft['hp']==approach['hp'],(approach,soft)
    snap('01-soft-peat-and-firm-alternative')
    keys('F5')
    save=Path(soft['root'])/start.name
    for _ in range(60):
        if json.loads((save/'Quick.json').read_text())['Turn']==soft['turn']: break
        time.sleep(.1)
    else: raise RuntimeError('Private F5 save did not settle')
    destination=ROOT/'site-save'/start.name
    destination.mkdir(parents=True,exist_ok=True)
    signatures=hashes(save)
    for name in signatures: shutil.copy2(save/name,destination/name)
    stop('site-restart')
    enter_game(destination,signatures,'Overworld.17.7.0','site-continued')
    fresh=state('fresh-continue')
    for name in ('x','y','turn','hp','energy','softCost','underfoot'):
        assert fresh[name]==soft[name],(name,soft,fresh)
    keys('DownArrow')
    escaped=state('fresh-leaves-soft')
    assert escaped['turn']-fresh['turn']==10 and escaped['underfoot'] is None,escaped
finally:
    stop('site-run')
    after=call('final-environment','site-environment-after')
    previous=json.loads((ROOT/'environment-before.json').read_text())['data']['result']
    assert after==previous,(previous,after)
