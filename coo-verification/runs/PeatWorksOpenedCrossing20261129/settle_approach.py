from south_return import *

def go():
    start('fork-south-returned','south-clearing-fork',ZONE)
    state=observe('south-safe-snake-near-the-cutter')
    assert state['hp']==33 and not state['ready'] and state['order'] is None,state
    threat_saved=False
    for attempt in range(10):
        targets=[o for o in state['residents'] if o['BlueprintName']=='SariSnake']
        if state['ready'] and state['buyer']==[55,5]:
            break
        assert len(targets)<=1 and state['hp']>=19 and state['order'] is None,state
        if not targets:
            if not threat_saved:
                buy.keep('ThreatCleared',state['tick'],'south-clearing-fork')
                threat_saved=True
            keys('Period','Period','Period')
            state=observe('wait-for-ressa-to-return-'+str(attempt))
            continue
        dx=targets[0]['at'][0]-state['player'][0]
        dy=targets[0]['at'][1]-state['player'][1]
        if (dx,dy) in DIRECTIONS:
            keys(DIRECTIONS[(dx,dy)])
        else:
            keys('Period')
        state=observe('ordinary-defense-turn-'+str(attempt))
    else:
        raise RuntimeError(('no available buyer after bounded ordinary defense',state))
    keep=buy.keep
    buy.keep=lambda name,tick:keep('South'+name,tick,'south-clearing-fork')
    buy.keep('ApproachCleared',state['tick'])
    buy.book()
    call('watch-crossing','observe-cutter-after-south-return')
    try:
        buy.travel()
    finally:
        trail=call('read-crossing','south-carrier-passage')
        print(trail,flush=True)
    assert any(r.endswith(',52,3,AwaitingPickup') for r in trail['walk']),trail
    assert any(r.endswith(',52,3,Returning') for r in trail['walk']),trail
    buy.complete()

if __name__=='__main__':
    try: go()
    finally: stop()
