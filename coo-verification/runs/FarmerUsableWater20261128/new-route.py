from play_helpers import *
from importlib.machinery import SourceFileLoader
proof=SourceFileLoader('capture_water',str(ROOT/'capture-water.py')).load_module()
def assert_approach(state, fixture):
    resident=proof.farmer(state); water=proof.source(state)
    assert resident['sourceId']==fixture['full'],state
    assert resident['currentGoal']=='VisitWaterSourceGoal' and resident['health']==20,state
    assert water['Stock']==1 and water['available'],state
assert call('runtime-ready')['owned']
try:
    fixture=call('stage-supplies','new-fixture')
    old=json.loads((ROOT/'old-fixture.json').read_text())['data']['result']
    assert fixture == old,(fixture,old)
    keys('Period')
    first=call('inspect-settlement','new-first-wait')
    assert first['tick']==990,first
    assert_approach(first,fixture)
    print('Ordinary wait chooses the stocked cistern',first,flush=True)
    keys('Period','Period')
    travelling=call('inspect-settlement','new-enroute')
    assert travelling['tick']==1010,travelling
    assert_approach(travelling,fixture)
    keys('F5')
    subprocess.run([sys.executable,str(ROOT/'archive.py'),'EnRoute1010','fork-receipt.json'],check=True,capture_output=True)
    proof.snap('01-rerouted-in-sill')
    remaining=proof.distance(proof.farmer(travelling),proof.source(travelling))-1
    assert 0<remaining<19,travelling
    for _ in range(4):
        keys(*(['Period']*min(4,remaining)))
        reached=call('inspect-settlement')
        remaining=proof.distance(proof.farmer(reached),proof.source(reached))-1
        if remaining==0: break
        assert remaining>0 and proof.farmer(reached)['sourceId']==fixture['full'],reached
    assert remaining==0,reached
    assert proof.source(reached)['Stock']==1 and proof.farmer(reached)['health']==20,reached
    reached=call('inspect-settlement','new-arrived')
    print('Arrived without using stock',reached,flush=True)
    menu=proof.open_cistern()
    if menu['mode']=='WorldActionMenu':
        proof.snap('02-farmer-at-cistern')
        keys('Escape')
    else:
        print('Native menu mode',menu['mode'],flush=True)
        proof.snap('02-farmer-at-cistern')
finally:
    call('stop','new-route-stop')
    await_ready(lambda s:not s['playing'] and s['root'] is None,45)
