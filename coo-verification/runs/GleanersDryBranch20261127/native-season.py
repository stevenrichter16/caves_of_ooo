from branch_flow import *

call('start','start-receipt')
try:
    scene_input()
    title_new()
    saved=note('fresh-glade',seed=2,hp=40,drams=50)
    assert saved['source'] and (saved['source']['x'],saved['source']['y'])==(43,8),saved
    travel_map(43,10,'route-to-tine')
    take('InboundTine')
    purchase_hatchet()
    take('BoughtHatchet')
    travel_map(41,13,'return-to-glade')
    walk(43,9,'branch-approach')
    s=note('dry-first',hp=40,Raining=False)
    assert s['source']['visible'] and not s['source']['spent'] and s['tick']<1200
    assert any(r['Command']=='Harvest' for r in offers('first-dry-menu')['rows'])
    normal()
    wait_to(1200)
    wet=note('shower',Raining=True,tick=1200)
    assert wet['source']['ID']==s['source']['ID'] and not wet['source']['spent']
    assert not any(r['Command']=='Harvest' for r in offers('shower-menu')['rows'])
    snap('01-covered-in-shower')
    normal()
    wait_to(1800)
    ready=note('ready-again',Raining=False,tick=1800)
    menu=offers('dry-preparation-menu')
    assert any(r['Command']=='Harvest' and not r['IsDisabled'] for r in menu['rows']),menu
    snap('02-exposed-branch')
    select_world(lambda r:r['Command']=='Harvest')
    cut=note('cut',tick=1810)
    assert cut['source']['spent'] and cut['source']['ID']==ready['source']['ID']
    boards=[i for i in cut['items'] if i['BlueprintName']=='SalvagedTimber']
    assert len(boards)==1 and boards[0]['qty']==1
    snap('03-spent-branch')
    take('Cut')
    use_haul_timber(boards[0])
    shaped=note('shaped')
    assert not any(i['ID']==boards[0]['ID'] for i in shaped['items'])
    assert len([i for i in shaped['items'] if i['BlueprintName']=='FieldHaftComponent'])==1
    take('Shaped')
finally:
    leave('season-native')

fork('Shaped')
try:
    reloaded=note('shaped-fresh')
    assert all(reloaded[k]==shaped[k] for k in ('tick','hp','items','source','drams'))
    keys('I')
    if call('action-popup')['panel']==0:
        keys('Tab')
    keys('Slash','H','A','F','T','Enter')
    keys('F1')
    reader=call('reader-full','finished-haft-reader')
    assert reader['open'] and reader['blueprint']=='FieldHaftComponent',reader
    snap('04-finished-haft-after-continue')
finally:
    leave('season-reload')
