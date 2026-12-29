from play import *

def hear(label):
    s=call('hearing-state',label)
    info={k:s[k] for k in ('seed','zone','x','y','tick','hp','rod','reach','refusal','hunters','noise')}
    print(label,info,flush=True)
    return s

def start_scenario():
    call('refresh','initial-refresh')
    time.sleep(2)
    await_ready(lambda s:not s['playing'] and not s['compiling'],attempts=38)
    x=call('start-scenario','scenario-begin')
    await_ready(lambda s:s['playing'])
    call('focus')
    call('setup')
    s=await_ready(lambda s:s['player'] is not None,attempts=11)
    p=hear('scenario-arrival')
    assert p['seed']==64 and p['rod'] and p['zone']=='Overworld.10.11.1',p
    return x

def descend(maxdepth=5):
    s=hear('depths-origin')
    depth=int(s['zone'].rsplit('.',1)[-1])
    while depth<maxdepth:
        stairs=call('stairs',f'depth-{depth}-stairs')
        d=next(i for i in stairs if i['down'])
        walk(d['x'],d['y'],f'depth-{depth}-descent')
        keys('LeftShift+Period')
        p=hear(f'depth-{depth+1}-arrival')
        actual=int(p['zone'].rsplit('.',1)[-1])
        if actual!=depth+1:
            raise RuntimeError(('down refused',p))
        depth=actual
    return p

if __name__=='__main__':
    start_scenario()
    descend()
