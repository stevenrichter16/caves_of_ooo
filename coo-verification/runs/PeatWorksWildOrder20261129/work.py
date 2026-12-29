from play_helpers import *
from caravan_helpers import back_out, keep
from caravan_media import snap
from walk import walk
DIRECTIONS={(0,-1):'UpArrow',(1,0):'RightArrow',(0,1):'DownArrow',(-1,0):'LeftArrow',
  (-1,-1):'Y',(1,-1):'U',(-1,1):'B',(1,1):'N'}
TORCH='5af19e50c1904d1bae18f0978a67e61a'
FLASK='9873'
KIT='15138'

def state(label=None):
    return call('portable-clay-state',label)

def obj(s, id):
    return next(i for i in s['objects'] if i['ID']==id)

def cursor(rows, select, current, key='Display'):
    end=next(n for n,r in enumerate(rows) if select(r))
    start=next(n for n,r in enumerate(rows) if current(r))
    assert end is not None and start is not None
    if end!=start: keys(*(['DownArrow' if end>start else 'UpArrow']*abs(end-start)))
    return rows[end]

def seek(menu, pattern):
    predicate=(lambda r:r['Command']==pattern) if isinstance(pattern,str) else pattern
    return cursor(menu['rows'],lambda r:predicate(r) and not r['IsDisabled'],lambda r:r['Display']==menu['selected'])

def choose(menu, pattern, name=None):
    row=seek(menu,pattern)
    if name:
        actual=call('world-actions',name+'-row')
        assert actual['selected']==row['Display']
        snap(name)
    keys('Enter')
    return row

def work(x,y,label=None):
    back_out()
    s=call('current')
    keys('C',DIRECTIONS[(x-s['x'],y-s['y'])])
    return call('world-actions',label)

def aims(menu, owner_id, pattern):
    pred=(lambda row:row['Command']==pattern) if isinstance(pattern,str) else pattern
    if any(pred(r) for r in menu['rows']): return menu
    back=next((r for r in menu['rows'] if r['Command']=='PickCell'),None)
    row='PickTarget:'+owner_id
    if back and not any(r['Command']==row for r in menu['rows']):
        choose(menu,'PickCell')
        menu=call('world-actions')
    if any(r['Command']==row for r in menu['rows']):
        choose(menu,row)
        menu=call('world-actions')
    return menu

def pack_action(selector, command, receipt=None):
    back_out(); keys('I')
    s=call('pack-cursor')
    for _ in range(8):
        if s['panel']==1: break
        keys('Tab');s=call('pack-cursor')
    assert s['panel']==1,s
    ids=[i for i,e in enumerate(s['rows']) if e['id']]
    pred=(lambda r:r['id']==selector) if isinstance(selector,str) else selector
    end=next(i for i in ids if pred(s['rows'][i]))
    n=ids.index(end)-ids.index(s['cursor'])
    if n: keys(*(['DownArrow' if n>0 else 'UpArrow']*abs(n)))
    keys('Enter')
    s=call('pack-cursor',receipt); return pick_item_action(s,command)

def pick_item_action(s, command):
    pred=(lambda r:r['command']==command) if isinstance(command,str) else command
    end=next(i for i,r in enumerate(s['actions']) if pred(r))
    n=end-s['popupCursor']
    if n: keys(*(['DownArrow' if n>0 else 'UpArrow']*abs(n)))
    keys('Enter')
    back_out()
    return s['actions'][end]

def by_prefix(prefix): return lambda r:r['Command'].startswith(prefix)

def contact(x,y,identity,prefix):
    menu=work(x,y)
    pred=by_prefix(prefix)
    return aims(menu,identity,pred),pred

def loot_locker(identity):
    back_out()
    current=call('current')
    if (current['x'],current['y'])==(63,7):keys('Numpad1','Numpad7')
    else:walk(61,7,'back-to-locker')
    menu=aims(work(61,6), '13286','OpenContainer')
    choose(menu,'OpenContainer')
    c=call('pickup-state','locker-before-'+identity)
    assert c['open'] and c['container']=='13286'
    i=next(i for i,row in enumerate(c['items']) if row['ID']==identity)
    n=i-c['cursor']
    if n: keys(*(['DownArrow' if n>0 else 'UpArrow']*abs(n)))
    keys('Enter')
    back_out()
