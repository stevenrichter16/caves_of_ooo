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

def reply(text):
    alphabet="abcdefghilmnopqrstuvwxyz"
    ds=call('dialogue')
    i=next(i for i,t in enumerate(ds['choices']) if text.lower() in t.lower())
    keys(alphabet[i].upper())
    if call('dialogue')['choices']==ds['choices']:
        keys(alphabet[i].upper())
try:
    at=approach('registrar-route')
    print('Reached registrar',at,flush=True)
    use(at,'Chat')
    reply('Is something wrong here?')
    reply("I'll see to it.")
    print('Accepted the registrar work',call('find-posted-docs','after-accept-documents'),flush=True)
    for _ in range(3):
        if call('current')['mode']=='Normal': break
        keys('Escape')
    assert call('current')['mode']=='Normal'
    at=approach('manifest-route')
    use(at,'ReadDocument')
    read=call('read-fact','read-manifest-receipt')
    print('Read posted manifest',read,flush=True)
    assert read['read']==1
    for _ in range(3):
        if call('current')['mode']=='Normal': break
        keys('Escape')
    assert call('current')['mode']=='Normal'
    if not read['open']: keys('Period')
    route=call('read-fact','caravan-condition')
    assert route['open'] and not route['signed'],route
    keys('F5')
    subprocess.run([sys.executable,str(ROOT/'archive.py'),'ManifestEntered','fork-receipt.json'],check=True,capture_output=True)
    print('Opened the route in normal play',route,flush=True)
finally:
    call('stop','manifest-walk-stop')
    await_ready(lambda s:not s['playing'] and s['root'] is None,45)
