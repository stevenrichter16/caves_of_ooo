from play_helpers import *
from caravan_helpers import choose
from caravan_media import snap

if '--resume' not in sys.argv:
    s=call('runtime-ready')
    assert not s['playing'] and not s['compiling'] and s['root'] is None,s
    call('fork-local','fork-receipt')
    await_ready(lambda s:s['playing'] and s['owned'] and not s['compiling'],45)
    call('focus');call('input-playtest');call('setup')
call('enable-owned-keyboard')
for _ in range(4):
    if not call('boot-state')['boot']: break
    keys('C')
    time.sleep(.45)
await_ready(lambda s:s['zone']=='Overworld.10.11.0',25)
before=call('tool-state','live-before')
assert (before['x'],before['y'],before['tick'],before['hp'])==(15,13,3610,343),before
assert all(source['available'] is None for source in before['sources']),before
keys('I','Tab','U')
view=call('tool-state','live-tools-open')
assert view['visibleToolRows']>=10,view
assert 'Gathering & processing' in view['labels'] and 'Water & liquids' in view['labels'],view
assert all(t['section']=='Gathering' for t in view['rows'] if t['BlueprintName']=='CampSettlingTray'),view
assert view['panel']==6 and view['isOpen'] and view['tick']==3610,view
assert any(row['BlueprintName']=='LiquidFlask' and row['units']>1 for row in view['rows']),view
snap('01-tools-by-use')
keys('End')
end=call('tool-state','live-last-section')
assert end['cursor']==len(end['rows'])-1 and end['tick']==3610,end
assert 'Traps & fishing' in end['labels'],end
snap('02-tools-later-sections')
keys('Home')
keys('G')
copies=call('tool-state','live-all-copies')
assert len(copies['rows'])>len(view['rows']) and copies['tick']==3610,copies
keys('G')
regrouped=call('tool-state','live-regrouped')
assert len(regrouped['rows'])==len(view['rows']) and regrouped['tick']==3610,regrouped
def select(item_id,label):
    state=call('tool-state')
    row=next(row for row in state['rows'] if row['ID']==item_id)
    count=row['index']-state['cursor']
    if count: keys(*(['DownArrow' if count>0 else 'UpArrow']*abs(count)))
    picked=call('tool-state',label)
    assert picked['selected']==item_id and picked['tick']==3610,picked
    return row,picked

scraper,_=select('2144','live-scraper')
assert not any(op['ready'] and not op['setup'] for op in scraper['operations']),scraper
snap('03-scraper-tools')
tray,_=select('2134','live-standing-tray')
assert any(op['ready'] and 'gather' in op['title'].lower() for op in tray['operations']),tray
snap('04-ready-tray-tools')
keys('Enter')
menu=call('world-actions','live-native-tray-menu')
assert any(row['Command']=='GatherTray' and not row['IsDisabled'] for row in menu['rows']),menu
snap('05-native-gather')
choose(menu,'GatherTray')
after=call('tool-state','live-gathered')
assert after['tick']==3620 and after['hp']==343 and (after['x'],after['y'])==(15,13),after
assert any(source['ID']=='2105' and source['available']==3 for source in after['sources']),after
assert sum(item['n'] for item in after['loot'] if item['BlueprintName']=='VentScale')==1,after
print({'result':'Exact installed tray through Tools and its native action','tick':after['tick'],'loot':after['loot'],'stock':after['sources']},flush=True)
