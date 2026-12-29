from play_helpers import *
moves={(0,-1):'UpArrow',(0,1):'DownArrow',(-1,0):'LeftArrow',(1,0):'RightArrow',
       (-1,1):'Numpad1',(1,1):'Numpad3',(-1,-1):'Numpad7',(1,-1):'Numpad9'}
def approach(plan):
    for _ in range(7):
        route=call(plan)
        if route['distance']==1: return route
        assert route['Usable'] and route['steps'],route
        keys(*[moves[tuple(pair)] for pair in route['steps'][:(5 if route['distance'] > 6 else 2)]])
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
def visit_exchange(label):
    at=approach('market-route')
    assert at['distance']==1 and at['id']=='15262',at
    use(at,'Chat')
    reply("Let's trade.")
    trade=call('trade-view',label)
    assert trade['trade'] and trade['vendor']['id']=='15262',trade
    return trade

def back_out():
    for _ in range(4):
        if call('current')['mode']=='Normal': return
        keys('Escape')
    raise RuntimeError('Could not close trade and chat normally')

def keep(name):
    assert call('current')['mode']=='Normal'
    keys('F5')
    subprocess.run([sys.executable,str(ROOT/'archive.py'),name,'fork-receipt.json'],
                   check=True,capture_output=True)

def route():
    at=approach('registrar-route')
    use(at,'Chat')
    reply('Is something wrong here?')
    reply("I'll see to it.")
    back_out()
    at=approach('manifest-route')
    use(at,'ReadDocument')
    back_out()
    keys('Period')
    r=call('read-fact')
    assert r['read']==1 and r['open'] and not r['signed'],r
    return r
