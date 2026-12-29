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
    at=approach('manifest-route')
    print('Reached original posted manifest',at,flush=True)
    use(at,'ReadDocument')
    read=call('current','read-original-manifest')
    print('Reader opened',read['mode'],read['tick'],flush=True)
    assert 'Reader' in read['mode'],read
    for _ in range(3):
        if call('current')['mode']=='Normal': break
        keys('Escape')
    assert call('current')['mode']=='Normal'
    registrar=approach('registrar-route')
    print('Reached registrar',registrar,flush=True)
    use(registrar,'Chat')
    s=call('dialogue','registrar-choices-after-reading')
    print(s,flush=True)
    assert s['open'] and s['choices']
    keys('Escape')
    if call('current')['mode']=='Normal':
        keys('F5')
        subprocess.run([sys.executable,str(ROOT/'archive.py'),'RegistrarRead','fork-receipt.json'],check=True,capture_output=True)
finally:
    call('stop','registrar-control-stop')
    await_ready(lambda s:not s['playing'] and s['root'] is None,45)
