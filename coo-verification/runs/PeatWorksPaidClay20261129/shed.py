from buy import *

LAND=(55,7)
STILL_AT=(54,7)
BOX_AT=(56,7)
HEAT=(53,8)


def prepare():
    state=call('current')
    if state['zone']=='WorldMap': keys('LeftShift+Period')
    s=observe('safer-shed-return')
    if not (ROOT/'archives/KitRecovered/receipt.json').exists():
        keep('KitRecovered',s['tick'])
    supplied=call('supply-empty-shed-box','tracked-empty-shed-box')
    assert supplied['contents']==0,supplied
    print('Controlled extra empty camp box',supplied,flush=True)
    walk(*LAND,'enter-dry-shed-landing',minimum_health=6)
    install(STILL,*STILL_AT)
    install(supplied['ID'],*BOX_AT)
    q=by_prefix('PlanFieldPickup|')
    choose(aims(work(*STILL_AT,'plan-shed-from-the-still'),STILL,q),q)
    back_out()
    plan=observe('new-shed-layout')
    assert plan['plan']['location']==list(LAND) and plan['plan']['storage']==supplied['ID'],plan
    walk(*HEAT,'place-earned-torch-by-dry-shed',minimum_health=6)
    pack_action(TORCH,'drop','drop-earned-torch-at-shed')
    walk(*LAND,'return-to-dry-shed-still',minimum_health=6)
    q=by_prefix(f'BakeClay|{FLASK}|12')
    choose(aims(work(*STILL_AT,'bake-mire-at-the-shed'),STILL,q),q,'01-bake-clay-at-peat-works')
    back_out()
    baked=observe('clay-from-original-mire-at-shed')
    cargo=next(i for i in baked['pack'] if i['BlueprintName']=='FireClay')
    assert cargo['units']==1 and any(i['ID']==FLASK and i['volume']==4 for i in baked['pack']),baked
    pack_action(cargo['ID'],lambda row:row['command']=='put_container' and 'camp box' in row['display'].lower(),'stock-shed-box')
    s=observe('stored-exact-clay')
    assert s['contents']==[{**cargo,'held':supplied['ID']}],s
    keep('Stocked',s['tick'])

if __name__=='__main__': prepare()
