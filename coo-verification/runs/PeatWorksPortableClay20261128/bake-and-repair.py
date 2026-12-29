from play_helpers import *
from caravan_helpers import choose,keep
from caravan_media import snap
T='5af19e50c1904d1bae18f0978a67e61a'
def owner(state,id):
    return next(o for o in state['objects'] if o['ID']==id)
def clay(state):
    return sum(o['units'] for o in state['objects'] if o['BlueprintName']=='FireClay' and o['held']==state['actor'])
def state(label):
    return call('portable-clay-state', label)
def work(direction, label):
    keys('C',direction)
    return call('world-actions',label)
def bake(menu, index):
    row=next(x for x in menu['rows'] if x['Command']=='BakeClay|9873|12' and not x['IsDisabled'])
    assert 'Uses 10 fuel' in row['Hint'] and '4 mire stays' in row['Hint'], row
    before=state(f'before-bake-{index}')
    if index==1:
        cursor=next(i for i,x in enumerate(menu['rows']) if x['Display']==menu['selected'])
        delta=menu['rows'].index(row)-cursor
        if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
        snap('02-bake-heat-and-yield')
        menu=call('world-actions')
    choose(menu,'BakeClay|9873|12')
    after=state(f'after-bake-{index}')
    assert after['tick']==before['tick']+10 and after['hp']==41,after
    assert owner(after,'9873')['volume']==4 and owner(after,'10242')['volume']==12
    assert clay(after)==index, after
    assert 10.0<owner(before,T)['fuel']-owner(after,T)['fuel']<10.5,after
    return after
heated=call('world-actions')
one=bake(heated,1)
keys('RightArrow','RightArrow')
failed_menu=work('N','rig-one-clay-menu')
assert any(x['Command']=='RepairObject' for x in failed_menu['rows']),failed_menu
before=state('rig-one-clay-before')
choose(failed_menu,'RepairObject')
refused=state('rig-one-clay-refused')
assert before['tick']==refused['tick'] and clay(refused)==1 and owner(refused,'13167')['repaired'] is False,refused
if refused['mode']!='Normal': keys('Escape')
keys('LeftArrow','LeftArrow')
mire=work('UpArrow','pool-two-menu')
choose(mire,'FillLiquidVessel|15136|bog-mire')
draw=state('shed-mire-topped-up')
assert owner(draw,'15136')['volume']==4 and owner(draw,'9873')['volume']==12,draw
two=bake(work('N','heated-still-menu-two'),2)
assert owner(two,'13481')['volume']==60
keys('RightArrow','RightArrow')
m=work('N','rig-two-clay-menu')
cursor=next(i for i,x in enumerate(m['rows']) if x['Display']==m['selected'])
target=next(i for i,x in enumerate(m['rows']) if x['Command']=='RepairObject' and not x['IsDisabled'])
delta=target-cursor
if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
snap('03-rig-repair-bill')
before=state('before-rig-repair')
choose(call('world-actions'),'RepairObject')
fixed=state('after-rig-repair')
assert fixed['tick']==before['tick']+10 and fixed['hp']==41
assert clay(fixed)==0 and owner(fixed,'13167')['repaired'] is True,fixed
assert owner(fixed,'9873')['volume']==4 and owner(fixed,'15136')['volume']==4
repaired=work('N','rig-restored-forge-menu')
print(repaired,flush=True)
snap('04-restored-field-rig')
keys('Escape')
