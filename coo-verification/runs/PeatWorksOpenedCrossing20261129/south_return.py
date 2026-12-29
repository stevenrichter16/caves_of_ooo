from opened_route import *

def go():
    start('fork-north-layout','south-fork',ZONE)
    original=observe('south-loaded-layout-reopened')
    assert original['tick']==4940 and original['order'] is None and original['hp']==33,original
    call('grid','south-initial-grid')
    for x,y in ((42,3),(42,4),(42,8),(43,11),(51,12),(57,10),(57,6),(55,4)):
        walk(x,y,f'south-escape-{x}-{y}',minimum_health=18)
    available=observe('returned-by-the-long-way')
    assert available['hp']>=19,available
    buy.keep('SouthReturned',available['tick'],'south-fork')
    assert available['ready'] and available['buyer']==[55,5],available
    keep=buy.keep
    buy.keep=lambda name,tick:keep('South'+name,tick,'south-fork')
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
