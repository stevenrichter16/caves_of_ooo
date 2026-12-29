from play_helpers import *
from caravan_media import snap
def check(label, name=None, tick=None, contains=None):
    s=call('active-ledgers',label)
    if tick is not None: assert s['tick']==tick,s
    if name is not None:
        view=[e for e in s['canvases'] if e['name']==name]
        assert len(view)==1,(label,s)
        if contains is not None: assert contains.lower() in ' '.join(view[0]['labels']).lower(),(label,view)
    return s
def select_tool(item):
    tools=call('tool-state')
    row=next(row for row in tools['rows'] if row['ID']==item)
    delta=row['index']-tools['cursor']
    if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
    assert call('tool-state')['selected']==item
def choose_exact(cmd):
    for _ in range(3):
        m=call('world-actions')
        pos=next(i for i,r in enumerate(m['rows']) if r['Command']==cmd and not r['IsDisabled'])
        idx=next(i for i,r in enumerate(m['rows']) if r['Display']==m['selected'])
        if pos==idx: keys('Enter');return
        keys(*(['DownArrow' if pos>idx else 'UpArrow']*abs(pos-idx)))
    raise RuntimeError('Exact row could not be selected')
start=call('runtime-ready')
assert not start['playing'] and not start['compiling'] and start['root'] is None,start
call('fork-local','fork-receipt')
await_ready(lambda s:s['playing'] and s['owned'] and not s['compiling'],55)
call('focus');call('input-playtest');call('setup');call('enable-owned-keyboard')
for i in range(4):
    if not call('boot-state')['boot']: break
    keys('C');time.sleep(.45)
await_ready(lambda s:s['zone']=='Overworld.10.11.0',35)
check('continued',tick=3610)
keys('I','Tab','U')
select_tool('2134')
keys('Enter')
check('world-menu','WorldActionLedger',3610,'settling tray')
keys('DownArrow')
s=check('gather-highlight','WorldActionLedger',3610,'gather')
assert s['selected']=='GatherTray',s
snap('01-world-actions')
keys('F1')
r=check('world-reader','AnnouncementLedger',3610,'settling tray')
assert not any(v['name']=='WorldActionLedger' for v in r['canvases']),r
snap('02-object-reader')
keys('Escape')
restored=check('world-menu-restored','WorldActionLedger',3610)
assert restored['selected']=='GatherTray',restored
choose_exact('GatherTray')
done=call('tool-state','gathered-from-new-menu')
assert done['tick']==3620 and any(e['BlueprintName']=='VentScale' and e['n']==1 for e in done['loot']),done
for key,name,content,label in [
    ('Q','QuestJournalLedger',None,'quest-journal'),('F','FactionStandingsLedger',None,'faction-standing'),
    ('F2','WorldLogLedger','world log','world-log'),('M','Abilities Ledger',None,'abilities'),
    ('F1','AnnouncementLedger',None,'controls'),('F10','Spell Effects Ledger',None,'spell-effects')]:
    keys(key)
    check(label,name,3620,content)
    if key=='M': snap('03-abilities')
    keys('Escape')
    clear=check(label+'-closed',tick=3620)
    assert all(v['name']!=name for v in clear['canvases']),clear
keys('Escape')
check('pause','Pause Ledger',3620,'save')
keys('DownArrow','DownArrow','DownArrow','Enter')
check('graphics','Pause Ledger',3620,'graphics')
snap('04-graphics')
keys('Escape','DownArrow','Enter')
check('audio','Pause Ledger',3620,'audio')
keys('Escape','Escape')
check('after-pause',tick=3620)
print('Native UI routes and exact placed tray action passed',flush=True)
