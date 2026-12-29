from work import *

def pick_torch():
    keys('G')
    if call('current')['mode']!='Normal':
        c=call('pickup-state','loose-torch-pickup')
        assert c['open'],c
        idx=next(i for i,o in enumerate(c['items']) if o['ID']==TORCH)
        diff=idx-c['cursor']
        if diff: keys(*(['DownArrow' if diff>0 else 'UpArrow']*abs(diff)))
        keys('Enter')
        back_out()
    assert obj(state(),TORCH)['held']==state()['actor']

def count_clay(s):
    return sum(o['units'] for o in s['objects'] if o['BlueprintName']=='FireClay' and o['held']==s['actor'])

if __name__=='__main__':
    s=state('prep-start')
    assert s['zone']=='Overworld.17.7.0' and (s['x'],s['y'],s['tick'])==(63,7,3020),s
    for id in ('15132','15130','15133','15126','15131'):
        loot_locker(id)
        print('Recovered locker supply',id,flush=True)
    keep('LockerSupplies')
    walk(34,9,'natural-mire-approach')
    menu=work(34,8,'prep-mire-menu')
    choose(menu,'FillLiquidVessel|13481|bog-mire')
    s=state('prep-full')
    assert obj(s,FLASK)['volume']==12 and obj(s,'13481')['volume']==48
    menu=work(34,10,'prep-dry-kit-menu')
    choose(menu,lambda r:r['Command'].startswith('SetDown|') and r['Command'].endswith('|'+KIT))
    pack_action(TORCH,'drop','prep-torch-popup')
    s=state('prep-heat')
    assert obj(s,TORCH)['flame'] and obj(s,TORCH)['held'] is None,s
    for i in (1,2):
        menu=aims(work(34,10,f'prep-bake-{i}-menu'),KIT,'BakeClay|9873|12')
        choose(menu,'BakeClay|9873|12')
        s=state(f'prep-bake-{i}')
        assert count_clay(s)==i and obj(s,FLASK)['volume']==4,s
        menu=work(34,8,'prep-natural-pool-after-'+str(i))
        if i==1:
            choose(menu,'FillLiquidVessel|13481|bog-mire')
            assert obj(state('prep-refill'),FLASK)['volume']==12
        else:
            group=next((r for r in menu['rows'] if r['Command'].startswith('ToolGroup|pour')),None)
            if group:
                choose(menu,group['Command']);menu=call('world-actions','prep-empty-flask-options')
            choose(menu,lambda r:r['Command'].startswith('PourLiquidVessel|bog-mire|4|') and r['Command'].endswith('|34|8'))
            assert obj(state('prep-empty'),FLASK)['volume']==0
    menu=aims(work(34,10,'prep-pack-kit'),KIT,by_prefix('TakeUp|'))
    choose(menu,by_prefix('TakeUp|'))
    pick_torch()
    s=state('prep-packed')
    assert obj(s,KIT)['held']==s['actor'] and obj(s,TORCH)['held']==s['actor'] and obj(s,TORCH)['fuel']>16 and obj(s,FLASK)['volume']==0 and count_clay(s)==2,s
    assert obj(s,'15135')['volume']==12 and obj(s,'15136')['volume']==12
    print('Prepared two clay, packed heat and empty flask',s['tick'],s['hp'],obj(s,TORCH)['fuel'],flush=True)
    keep('PumpMaterials')
