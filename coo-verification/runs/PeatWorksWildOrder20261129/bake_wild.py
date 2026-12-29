from wild import *

LAND=(49,6)
STILL_AT=(49,7)
HEAT=(50,6)


def bake():
    source=(ROOT/'fork-visitor.cs').read_text()
    old='/runs/PeatWorksCutter20261129/archives/VisitorSeen/'
    with_heat=(ROOT/'archives/WildWithHeat/receipt.json').exists()
    local='/runs/PeatWorksWildOrder20261129/archives/'+('WildWithHeat' if with_heat else 'WildStillAndMire')+'/'
    assert old in source
    (ROOT/'fork-earned-mire.cs').write_text(source.replace(old,local))
    start('fork-earned-mire','fork-receipt',ZONE)
    prior=observe('wild-mire-reopened')
    native={o['ID'] for o in prior['residents'] if o['BlueprintName'] in ('MawToad','SariSnake')}
    assert len(native)==4 and any(o['ID']==FLASK and o['volume']==12 for o in prior['pack']),prior
    if not with_heat:
        get_torch()
        s=observe('wild-package-before-placement')
        keep_new('WildWithHeat',s['tick'])
    else:
        assert any(item['ID']==TORCH for item in prior['pack']),prior
    walk(*LAND,'approach-middle-shed-landing',minimum_health=18)
    install(STILL,*STILL_AT)
    walk(*HEAT,'approach-middle-shed-heat',minimum_health=18)
    pack_action(TORCH,'drop','place-original-heat')
    walk(*LAND,'approach-middle-shed-bake',minimum_health=18)
    q=by_prefix(f'BakeClay|{FLASK}|12')
    choose(aims(work(*STILL_AT,'middle-shed-bake-menu'),STILL,q),q,'02-bake-in-the-original-wild')
    back_out()
    s=observe('wild-clay-produced')
    cargo=[o for o in s['pack'] if o['BlueprintName']=='FireClay']
    assert len(cargo)==1 and cargo[0]['units']==1 and any(o['ID']==FLASK and o['volume']==4 for o in s['pack']),s
    remaining={o['ID'] for o in s['residents'] if o['BlueprintName'] in ('MawToad','SariSnake')}
    assert remaining <= native,s
    keep_new('WildProducedClay',s['tick'])
    print('Original still baked exact clay',cargo[0]['ID'],'with original survivors',remaining,s['tick'],s['hp'],s['ready'],flush=True)


if __name__=='__main__':
    try: bake()
    finally: stop()
