from flow import *

try:
    boot(2900)
    s=snapshot('raw-start',tick=2900,hp=40)
    assert [f['ID'] for f in s['fish']]==[RAW]
    assert not any(f['ready'] for f in s['fires'])
    open_picked_fish()
    visible_guide('away-guide','No usable fire within reach')
    a=raw_popup('away-action')
    assert any('DisabledCode=no_fire' in x for x in a['actions']),a
    assert any('Command=Eat' in x for x in a['actions']),a
    capture_to('01-cook-unavailable')
    select_item('cook this stack beside a fire')
    d=snapshot('away-after-attempt',tick=2900,hp=40)
    assert d['fish']==s['fish']
    normal()
    travel_map(41,13,'to-gleaners')
    walk(41,9,'field-fire-approach')
    hot=snapshot('ready-fire',hp=40)
    f=next(f for f in hot['fires'] if f['ID']==FIRE)
    assert f['nearby'] and f['ready'] and f['FiniteCooking'],f
    save('AtReadyFire','purchased-fork-receipt.json')
    open_picked_fish()
    visible_guide('ready-guide','Right now you can')
    a=raw_popup('ready-action')
    assert any('Command=Cook |' in x and '=no_fire' not in x for x in a['actions']),a
    capture_to('02-cook-ready')
    select_item('cook this stack beside a fire')
    r=snapshot('just-cooked',tick=hot['tick']+10,hp=40)
    assert len(r['fish'])==1 and r['fish'][0]['BlueprintName']=='RoastedLakePerch' and r['fish'][0]['count']==1 and not r['fish'][0]['isOriginal'],r
    postfire=next(v for v in r['fires'] if v['ID']==FIRE)
    print('fuel before and after',f['fuel'],postfire['fuel'],flush=True)
    normal()
    save('Roasted','purchased-fork-receipt.json')
finally:
    shutdown('first-pass')
