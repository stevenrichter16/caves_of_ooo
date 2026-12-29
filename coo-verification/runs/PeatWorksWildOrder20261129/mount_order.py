from bake_wild import *
import buy

BOX_AT=(48,6)


def earn_box():
    s=observe('start-earned-box-leg')
    if s['hp']<=32 and any(e['ID']=='2706' and e['BlueprintName']=='HealingTonic' for e in s['pack']):
        pack_action('2706','ApplyTonic','optional-own-tonic')
    for x,y in [(47,13),(35,16),(28,15)]:
        walk(x,y,'west-salvage-'+str(x),minimum_health=18)
    q=aims(work(27,16,'local-timber-harvest'),'16884','Harvest')
    choose(q,'Harvest');back_out()
    w=call('timber-and-box','wild-four-timbers')
    timber=next(e for e in w['found'] if e['BlueprintName']=='SalvagedTimber' and e['held']=='2699')
    assert timber['units']==4,w
    keys('I')
    for _ in range(7):
        if call('pack-cursor')['panel']==4:break
        keys('Tab')
    assert call('pack-cursor')['panel']==4
    keys('P')
    v=call('recipes-view','wild-exact-box-recipe')
    assert v['subtab']=='Recipes',v
    choices=[i for i,row in enumerate(v['rows']) if not row['header']]
    index=next(i for i in choices if v['rows'][i]['name']=='make_camp_box' and v['rows'][i]['id']==timber['ID'] and not v['rows'][i]['disabled'])
    delta=choices.index(index)-choices.index(v['cursor'])
    if delta:keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
    selected=call('recipes-view','wild-box-menu-selection')
    assert selected['cursor']==index,selected
    keys('Enter');back_out()
    identity=call('track-earned-box','wild-exact-earned-box')
    current=observe('wild-box-in-pack')
    assert any(o['ID']==identity for o in current['pack']),current
    assert not any(o['ID']==timber['ID'] for o in current['pack']),current
    keep_new('WildEarnedBox',current['tick'])
    return identity


def go():
    source=(ROOT/'fork-visitor.cs').read_text().replace('/runs/PeatWorksCutter20261129/archives/VisitorSeen/','/runs/PeatWorksWildOrder20261129/archives/WildProducedClay/')
    (ROOT/'fork-produced-clay.cs').write_text(source)
    start('fork-produced-clay','fork-receipt',ZONE)
    intro=observe('new-clay-for-ordinary-order')
    original={o['ID'] for o in intro['residents'] if o['BlueprintName'] in ('MawToad','SariSnake')}
    initial=json.loads((ROOT/'original-visitor.json').read_text())['data']['result']
    admitted={o['ID'] for o in initial['residents'] if o['BlueprintName'] in ('MawToad','SariSnake')}
    assert len(admitted)==4 and original <= admitted and intro['still']==list(STILL_AT) and intro['order'] is None,intro
    clay=next(o for o in intro['pack'] if o['BlueprintName']=='FireClay' and o['units']==1)
    box=earn_box()
    for x,y in [(35,16),(47,13),LAND]:walk(x,y,'return-for-the-work-'+str(x),minimum_health=18)
    install(box,*BOX_AT)
    pred=by_prefix('PlanFieldPickup|')
    choose(aims(work(*STILL_AT,'plan-middle-shed-pickup'),STILL,pred),pred)
    back_out()
    plan=observe('middle-shed-with-earned-box')
    assert plan['plan']['storage']==box and plan['plan']['location']==list(LAND),plan
    pack_action(clay['ID'],lambda row:row['command']=='put_container' and 'camp box' in row['display'].lower(),'store-wild-clay')
    stocked=observe('middle-shed-with-exact-clay')
    assert [e['ID'] for e in stocked['contents']]==[clay['ID']],stocked
    keep_new('WildStocked',stocked['tick'])
    buy.book()
    buy.travel()
    buy.complete()
    final=observe('wild-same-rig-restored')
    assert final['drams']==16 and final['rig']['repaired'] and final['hp']>18,final
    assert {o['ID'] for o in final['residents'] if o['BlueprintName'] in ('MawToad','SariSnake')} <= original,final

if __name__=='__main__':
    try:go()
    finally:stop()
