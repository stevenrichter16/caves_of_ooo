from importlib.machinery import SourceFileLoader
from caravan_helpers import *
from caravan_media import snap
from walk import walk
merchant=SourceFileLoader('earn_tools',str(ROOT/'earn-tools.py')).load_module()

def approach_target(target):
    s=call('current')
    d=(target['x']-s['x'],target['y']-s['y'])
    assert d in merchant.moves,(target,s)
    keys('C',merchant.moves[d]);view=call('world-actions')
    return view

def exact(view,id,wanted):
    if any(r['Command']==wanted for r in view['rows']):return view
    choice='PickTarget:'+id
    if not any(r['Command']==choice for r in view['rows']):
        merchant.select(view,'PickCell');view=call('world-actions')
    merchant.select(view,choice);view=call('world-actions')
    assert any(r['Command']==wanted for r in view['rows']),view
    return view

def choose_before(view,command,png):
    for _ in view['rows']:
        current=view['selected'];names=[row['Display'] for row in view['rows']]
        wanted=next(row['Display'] for row in view['rows'] if row['Command']==command and not row['IsDisabled'])
        if current==wanted:break
        keys('DownArrow' if names.index(current)<names.index(wanted) else 'UpArrow');view=call('world-actions')
    else: raise RuntimeError('Could not select native action')
    snap(png);keys('Enter')

def processing(id,prefix):
    keys('I');s=call('pack-cursor')
    for _ in range(7):
        if s['panel']==1:break
        keys('Tab');s=call('pack-cursor')
    assert s['panel']==1,s
    ids=[i for i,row in enumerate(s['rows']) if row['id']]
    dest=next(i for i in ids if s['rows'][i]['id']==id)
    n=ids.index(dest)-ids.index(s['cursor'])
    if n:keys(*(['DownArrow' if n>0 else 'UpArrow']*abs(n)))
    keys('Enter');current=call('pack-cursor','gravel-item-actions')
    i=next(i for i,row in enumerate(current['actions']) if row['command'].startswith(prefix))
    n=i-current['popupCursor']
    if n: keys(*(['DownArrow' if n>0 else 'UpArrow']*abs(n)))
    assert call('pack-cursor')['popupCursor']==i
    snap('04-screening-the-gravel');keys('Enter');back_out()

s=call('bank-state','both-at-first-open');old=json.loads((ROOT/'exposed-bank.json').read_text())['data']['result']
for key in ('x','y','tick','hp','purse','deposit','stock'):assert s[key]==old[key],(key,s[key],old[key])
view=exact(approach_target(s['deposit']),s['deposit']['ID'],'GatherSillBankGravel')
assert any(r['Command']=='Harvest' for r in view['rows']),view
(ROOT/'both-open-actions.json').write_text(json.dumps(view,indent=2)+'\n')
if len(sys.argv)>1 and sys.argv[1]=='direct':
    choose_before(view,'Harvest','06-hand-pick')
    s=call('bank-state','direct-sand-only');assert s['deposit']['spent'] and any(o['BlueprintName']=='SilverSand' for o in s['stock']) and not any(o['BlueprintName']=='CoarseGrit' for o in s['stock']),s
    raise SystemExit(0)
choose_before(view,'GatherSillBankGravel','03-both-packet-choices')
g=call('bank-state','whole-packet'); item=next(i for i in g['stock'] if i['BlueprintName']=='SillBankGravel')
assert g['deposit']['spent'] and item['contents']=='SilverSand:1:0;CoarseGrit:1:2' and item['n']==1 and item['weight']==2,g
processing(item['ID'],'MaterialProcess|screen_size_grades|')
s=call('bank-state','two-fractions');print('Two fractions',s['tick'],s['hp'],[(i['ID'],i['BlueprintName'],i['n']) for i in s['stock'] if i['BlueprintName'] in ('CoarseGrit','SilverSand','HandSieve')],flush=True)
assert s['deposit']['spent'] and not any(i['ID']==item['ID'] for i in s['stock']),s
assert {i['BlueprintName']:i['n'] for i in s['stock'] if i['BlueprintName'] in ('SilverSand','CoarseGrit')}=={'SilverSand':1,'CoarseGrit':1},s
keep('TwoFractions')
