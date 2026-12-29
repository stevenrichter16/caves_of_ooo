from play_helpers import *
moves={(0,-1):'UpArrow',(0,1):'DownArrow',(-1,0):'LeftArrow',(1,0):'RightArrow',
       (-1,1):'Numpad1',(1,1):'Numpad3',(-1,-1):'Numpad7',(1,-1):'Numpad9'}
def approach(plan):
    for _ in range(8):
        route=call(plan)
        if route['distance']==1: return route
        assert route['Usable'] and route['steps'],route
        keys(*[moves[tuple(pair)] for pair in route['steps'][:12]])
    raise RuntimeError((plan,'no reachable contact in the native replay',route))
def choose(view,command):
    rows=view['rows']; idx=next(i for i,r in enumerate(rows) if r['Command']==command and not r['IsDisabled'])
    first=next(i for i,r in enumerate(rows) if r['Display']==view['selected'])
    if idx!=first: keys(*([('DownArrow' if idx>first else 'UpArrow')]*abs(idx-first)))
    keys('Enter')
def use(target,command):
    contact=(target['merchantX']-target['x'], target['merchantY']-target['y'])
    keys('C',moves[contact])
    menu=call('world-actions')
    if all(row['Command']!=command for row in menu['rows']):
        if any(row['Command']=='PickCell' for row in menu['rows']):
            choose(menu,'PickCell')
            menu=call('world-actions')
        choose(menu,'PickTarget:'+target['id'])
        menu=call('world-actions')
    choose(menu,command)
try:
    print(call('find-posted-docs','native-posted-documents'),flush=True)
    at=approach('wayboard-route')
    contact=(at['merchantX']-at['x'],at['merchantY']-at['y'])
    keys('C',moves[contact])
    menu=call('world-actions','wayboard-original-menu')
    print('Existing wayboard menu',menu,flush=True)
    assert not any(r['Command']=='ReadDocument' for r in menu['rows'])
    keys('Escape')
finally:
    call('stop','wayboard-control-stop')
    await_ready(lambda s:not s['playing'] and s['root'] is None,45)
