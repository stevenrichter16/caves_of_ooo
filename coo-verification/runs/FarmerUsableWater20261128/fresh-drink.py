from play_helpers import *
from importlib.machinery import SourceFileLoader
from shutil import copy2
proof=SourceFileLoader('capture_water',str(ROOT/'capture-water.py')).load_module()
def pos(value):
    return (value['x'],value['y'])
def aim_at_water():
    menu=proof.open_cistern()
    rows=menu['rows']
    index=next(i for i,a in enumerate(rows) if not a['IsDisabled']
               and (a['Command']=='DrawWaterAtWell' or a['Command'].startswith('DrawMeteredWaterAtWell|')))
    current=next(i for i,a in enumerate(rows) if a['Display']==menu['selected'])
    delta=index-current
    if delta:
        keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
    state=call('world-actions','drink-menu')
    assert state['selected']==rows[index]['Display'],(state,menu)
    return state
assert call('runtime-ready')['owned']
try:
    active=call('inspect-settlement','fresh-enroute')
    pinned=json.loads((ROOT/'new-enroute.json').read_text())['data']['result']
    assert active==pinned,(active,pinned)
    owner=call('check-goal-owner','fresh-exact-goal-owner')
    assert owner=={'exactOwner':True,'exactZone':True,'ground':True,'tick':1010},owner
    selected=aim_at_water()
    proof.snap('03-last-water-menu')
    status=call('current','before-last-water')
    keys('Enter')
    consumed=call('inspect-settlement','after-last-water')
    conditions=call('current','after-last-water-log')
    assert proof.source(consumed)['Stock']==0 and not proof.source(consumed)['available']
    if consumed['tick']==active['tick']:
        keys('Period')
    after=call('inspect-settlement','after-resident-turn')
    print('Traveler uses the last measured water',selected['selected'],consumed,after,conditions['log'][-6:],flush=True)
    assert after['tick']==active['tick']+10
    actor=proof.farmer(after)
    assert actor['sourceId'] is None and actor['currentGoal']!='VisitWaterSourceGoal' and actor['health']==20
    assert conditions['hp']==status['hp'] and conditions['mode']=='Normal'
    keys('C','RightArrow')
    call('world-actions','empty-cistern-menu')
    proof.snap('04-cistern-after-drinking')
    keys('Escape')
finally:
    call('stop','fresh-route-stop')
    await_ready(lambda s:not s['playing'] and s['root'] is None,45)
