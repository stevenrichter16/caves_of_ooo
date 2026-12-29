from play_helpers import *
from caravan_helpers import choose, back_out
def state(label):
    d=call('proof-state',label)
    print(label,{k:d[k] for k in ('zone','x','y','tick','hp','coldResistance','freeze','thaw','moisture','cellCold')},flush=True)
    return d
def pack_item(id):
    back_out()
    keys('I','Tab')
    d=call('pack-cursor')
    assert d['panel']==1,d
    available=[i for i,r in enumerate(d['rows']) if r['id'] is not None]
    target=next(i for i in available if d['rows'][i]['id']==id)
    delta=available.index(target)-available.index(d['cursor'])
    if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
    d=call('pack-cursor')
    assert d['rows'][d['cursor']]['id']==id,d
    keys('Enter')
    return call('pack-cursor')
def pack_action(view,predicate):
    matches=[i for i,r in enumerate(view['actions']) if predicate(r['command'])]
    assert len(matches)==1,view
    delta=matches[0]-view['popupCursor']
    if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
    check=call('pack-cursor')
    assert check['popupCursor']==matches[0],check
    keys('Enter')
def world_action(key,predicate,label):
    back_out()
    keys('C',key)
    view=call('world-actions',label)
    row=next((r for r in view['rows'] if predicate(r['Command'])),None)
    if row is None and any(r['Command'].startswith('PickTarget:') for r in view['rows']):
        choose(view,next(r['Command'] for r in view['rows'] if r['Command'].startswith('PickTarget:')))
        view=call('world-actions',label+'-target')
        row=next((r for r in view['rows'] if predicate(r['Command'])),None)
    if row is None and not any(r['Command'].startswith('ToolGroup|pour out') for r in view['rows']) and any(r['Command']=='PickCell' for r in view['rows']):
        choose(view,'PickCell')
        view=call('world-actions',label+'-cell')
        row=next((r for r in view['rows'] if predicate(r['Command'])),None)
    if row is None and any(r['Command'].startswith('ToolGroup|pour out') for r in view['rows']):
        choose(view,next(r['Command'] for r in view['rows'] if r['Command'].startswith('ToolGroup|pour out')))
        view=call('world-actions',label+'-pour')
        row=next((r for r in view['rows'] if predicate(r['Command'])),None)
    assert row is not None,view
    choose(view,row['Command'])
def item(state,id):
    return next(i for i in state['pack'] if i['ID']==id)
