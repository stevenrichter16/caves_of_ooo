from work import *
from start import start

ZONE='Overworld.17.7.0'
GAME='c6079358f8fc4e4d83fd8416612932e3'
CASE='17834'
BOX='17856'
STILL='17835'
TORCH='2067'
FLASK='9873'
RESSA='17836'


def observe(label):
    d=call('paid-state',label)
    print(label,d['tick'],d['player'],d['buyer'],d['hp'],d['ready'],d['order'],flush=True)
    return d


def take(owner, x, y, wanted):
    q=aims(work(x,y),owner,'OpenContainer')
    choose(q,'OpenContainer')
    u=call('pickup-state','take-'+wanted)
    assert u['container']==owner and u['open'],u
    i=next(n for n,row in enumerate(u['items']) if row['ID']==wanted)
    n=i-u['cursor']
    if n: keys(*(['DownArrow' if n>0 else 'UpArrow']*abs(n)))
    keys('Enter');back_out()


def install(kit,x,y):
    pred=lambda row:row['Command'].startswith('SetDown|') and row['Command'].endswith('|'+kit)
    choose(aims(work(x,y),kit,pred),pred)
    back_out()


def get_torch():
    keys('LeftShift+Comma')
    keys('B','B','B','LeftArrow','LeftArrow','LeftArrow','LeftShift+Period')
    s=call('current','torch-zone-arrival')
    assert s['zone']=='Overworld.11.10.0',s
    walk(52,7,'approach-old-torch',minimum_health=18)
    keys('G');back_out()
    keys('LeftShift+Comma')
    keys('U','U','U','RightArrow','RightArrow','RightArrow','LeftShift+Period')
    s=call('current','return-to-peat-works')
    assert s['zone']==ZONE,s
    v=observe('held-original-torch')
    assert any(i['ID']==TORCH for i in v['pack']),v


def get_mire():
    walk(35,9,'approach-main-cut',minimum_health=18)
    q='FillLiquidVessel|16178|bog-mire'
    choose(aims(work(34,8,'main-mire-quote'),'16178',q),q)
    back_out()
    s=observe('main-cut-filled')
    assert s['nativeMire']==48 and any(x['ID']==FLASK and x['volume']==12 for x in s['pack']),s


def get_still():
    walk(61,7,'approach-old-locker',minimum_health=18)
    take('15983',61,6,'17824')
    walk(63,7,'approach-still-case',minimum_health=18)
    choose(aims(work(63,6,'case-repair-menu'),CASE,'RepairObject'),'RepairObject')
    back_out()
    take(CASE,63,6,STILL)
    s=observe('earned-still')
    assert any(x['ID']==STILL for x in s['pack']),s


def setup_layout():
    walk(41,3,'approach-existing-camp-box',minimum_health=18)
    install(STILL,41,4)
    q=by_prefix('PlanFieldPickup|')
    choose(aims(work(41,4,'still-plan-menu'),STILL,q),q)
    back_out()
    s=observe('planned-still')
    assert s['plan']['storage']==BOX and s['plan']['location']==[41,3] and s['contents']==[],s
    walk(39,4,'set-torch-west-of-the-still',minimum_health=18)
    pack_action(TORCH,'drop','drop-exact-torch')
    walk(41,3,'return-to-bake-from-mire',minimum_health=18)
    q=by_prefix(f'BakeClay|{FLASK}|12')
    choose(aims(work(41,4,'bake-clay-menu'),STILL,q),q,'01-bake-clay-at-peat-works')
    back_out()
    s=observe('clay-made-from-the-main-cut')
    cargo=next(x for x in s['pack'] if x['BlueprintName']=='FireClay')
    assert cargo['units']==1 and any(x['ID']==FLASK and x['volume']==4 for x in s['pack']),s
    pack_action(cargo['ID'],lambda r:r['command']=='put_container' and 'camp box' in r['display'].lower(),'exact-box-put')
    s=observe('stored-exact-clay')
    assert [x['ID'] for x in s['contents']]==[cargo['ID']],s
    return cargo['ID']


def first():
    start('fork-intact','fork-receipt',ZONE)
    s=observe('intact-reopened')
    assert s['order'] is None and s['ready'] and s['nativeMire']==60,s
    get_torch()
    get_mire()
    get_still()
    setup_layout()

if __name__=='__main__':
    globals()[sys.argv[1]]()
