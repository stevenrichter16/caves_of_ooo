import buy
from wild import *

BOX = '17872'
CLAY = '17865'
LAND = (41,2)
STILL_POINT = (41,3)
BOX_POINT = (40,3)
BEND = (52,3)

def setup():
    start('fork-stocked','fork-receipt',ZONE)
    initial=observe('earned-stocked-branch')
    assert initial['tick']==4750 and initial['order'] is None and initial['box']==[48,6],initial
    assert [e['ID'] for e in initial['contents']]==[CLAY],initial
    pools=call('read-crossing','start-with-one-open-lane')
    assert pools['pools']==[{'x':52,'volume':0},{'x':53,'volume':12}],pools

    pack=by_prefix('PackUp|')
    choose(aims(work(49,7,'pack-next-to-the-still'),STILL,pack),pack)
    back_out()
    carried=observe('carrying-the-loaded-box-and-still')
    assert {BOX,STILL}.issubset({i['ID'] for i in carried['pack']}),carried
    keep_new('Carrying',carried['tick'])

    for target in [(52,4),BEND,(52,2),(47,1),(45,1),(43,1),LAND]:
        walk(*target,'north-route-'+str(target[0])+'-'+str(target[1]),minimum_health=18)

    install(STILL,*STILL_POINT)
    install(BOX,*BOX_POINT)
    plan=by_prefix('PlanFieldPickup|')
    choose(aims(work(*STILL_POINT,'choose-north-lane-plan'),STILL,plan),plan,'01-plan-from-the-north-lane')
    back_out()
    arranged=observe('north-layout-exact-and-stocked')
    assert arranged['plan']['location']==list(LAND) and arranged['plan']['storage']==BOX,arranged
    assert arranged['box']==list(BOX_POINT) and [e['ID'] for e in arranged['contents']]==[CLAY],arranged
    keep_new('NorthLayout',arranged['tick'])

def book_and_watch():
    for target in [(43,1),(47,1),(52,2),BEND,(52,4),(55,4)]:
        walk(*target,'return-'+str(target[0])+'-'+str(target[1]),minimum_health=18)
    buy.book()
    call('watch-crossing','observe-native-carrier-only')
    buy.travel()
    results=call('read-crossing','carrier-cell-sequence')
    outbound=[r for r in results['walk'] if r.endswith(',52,3,AwaitingPickup')]
    returning=[r for r in results['walk'] if r.endswith(',52,3,Returning')]
    assert outbound and returning,results
    buy.complete()

if __name__=='__main__':
    try:
        setup()
        book_and_watch()
    finally:
        stop()
