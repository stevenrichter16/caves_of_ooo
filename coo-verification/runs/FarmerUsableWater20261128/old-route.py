from play_helpers import *
assert call('runtime-ready')['owned']
try:
    placement=call('stage-supplies','old-fixture')
    print(placement,flush=True)
    state=call('inspect-settlement','old-before')
    assert sum(w['available'] for w in state['wells'])==1
    keys('Period')
    step=call('inspect-settlement','old-first-wait')
    print(step,flush=True)
    assert step['tick']==990 and step['farmers'][0]['currentGoal']=='MoveToGoal'
    assert step['farmers'][0]['sourceId'] is None
finally:
    call('stop','old-route-stop')
    await_ready(lambda s:not s['playing'] and s['root'] is None,45)
