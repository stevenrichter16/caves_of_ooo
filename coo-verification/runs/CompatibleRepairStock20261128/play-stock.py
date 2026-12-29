from play_helpers import *
from walk import walk
from caravan_media import snap
def state(name):
    return call('portable-clay-state',name)
def menu(direction):
    keys('C',direction)
    return call('world-actions')
def row(command, m):
    return next(x for x in m['rows'] if x['Command']==command and not x['IsDisabled'])
def highlight(command, m):
    for _ in range(3):
        target=row(command,m)
        after=m['rows'].index(target)
        first=next(i for i,x in enumerate(m['rows']) if x['Display']==m['selected'])
        delta=after-first
        if delta==0: return m
        keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
        m=call('world-actions')
    raise RuntimeError(f'Failed to reach {command}')
def act(command, m):
    highlight(command,m)
    keys('Enter')
def exact_tool(id):
    keys('I','Tab','U')
    v=call('tool-torch')
    i=next(x['index'] for x in v['rows'] if x['id']==id)
    delta=i-v['cursor']
    if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
    keys('Enter')
    p=call('tool-torch')
    assert p['owner']==id,p
    return p
s=call('runtime-ready')
assert not s['playing'] and not s['compiling'] and s['root'] is None,s
call('fork-local','fork-receipt')
await_ready(lambda s:s['playing'] and s['owned'] and not s['compiling'],55)
call('focus');call('input-playtest');call('setup');call('enable-owned-keyboard')
for _ in range(4):
    if not call('boot-state')['boot']:break
    keys('C');time.sleep(.45)
await_ready(lambda s:s['zone']=='Overworld.17.7.0',35)
assert state('start')['tick']==3020
walk(53,4,'at-north-shed')
act('FillLiquidVessel|15135|bog-mire',menu('Y'))
act('SetDown|Overworld.17.7.0|53|4|54|5|15138',menu('N'))
p=exact_tool('5af19e50c1904d1bae18f0978a67e61a')
i=next(x['i'] for x in p['actions'] if x['command']=='drop')
delta=i-p['popupIndex']
if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
p=call('tool-torch')
assert p['actions'][p['popupIndex']]['command']=='drop'
keys('Enter','Escape')
act('BakeClay|9873|12',menu('N'))
bake=state('one-baked')
assert bake['tick']==3150 and sum(o['units'] for o in bake['objects'] if o['BlueprintName']=='FireClay')==1,bake
keys('RightArrow','RightArrow')
m=menu('N')
row1=row('RepairObject',m)
assert '1 of 2 compatible measures in pack.' in row1['Hint'],row1
highlight('RepairObject',m)
call('world-actions','one-clay-menu')
before=state('before-refusal')
snap('01-one-of-two')
keys('Enter')
after=state('after-refusal')
assert before['tick']==after['tick']==3170 and after['hp']==41
assert before['objects']==after['objects']
assert any('1 of 2 compatible measures in pack.' in line for line in after['log']),after
print('Actual Peat one-clay quote and refusal matched at 3170 without spending a turn',flush=True)
