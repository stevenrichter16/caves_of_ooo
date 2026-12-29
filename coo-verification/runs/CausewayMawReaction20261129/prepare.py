from play_helpers import *
from caravan_helpers import choose,back_out
from walk import walk

def state(label):
    p=call('field-state',label)
    print(label,{k:p[k] for k in ('zone','x','y','hp','tick')},flush=True)
    return p

def menu(direction,label):
    keys('C',direction)
    return call('world-actions',label)

def row(view,prefix):
    return next(r['Command'] for r in view['rows'] if r['Command'].startswith(prefix) and not r['IsDisabled'])

if __name__=='__main__':
    s=state('earned-pump')
    assert any(i['BlueprintName']=='HandPump' for i in s['pack']),s
    if s['zone']=='Overworld.17.7.0' and not any(i['BlueprintName']=='SalvagedTimber' for i in s['pack']):
        walk(28,15,'walk-to-salvage')
        view=menu('B','salvage-menu')
        print([(r['Display'],r['Command']) for r in view['rows']],flush=True)
    else:
        raise RuntimeError('Expected the original Peat Works stock and pack')
