from cart_helpers import *
fork_saved('ColdHarness')
try:
    before=state('cold-before-fire')
    cart=owned_cart(before)
    assert cart['cut'] is False and cart['charred'] is False and cart['hp']==12
    torch=next(i for i in before['pack'] if i['BlueprintName']=='Torch')
    pack_open(torch['ID'])
    select_item('equip_manual')
    pick=call('body-picker','torch-slot-picker')
    if pick:
        chosen=next((i for i,p in enumerate(pick['slots']) if p['held'] is None),pick['cursor'])
        delta=chosen-pick['cursor']
        if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
        keys('Enter')
    if call('action-popup')['displace']:
        keys('Enter')
    back_out()
    equipped=state('torch-equipped')
    assert any(i['ID']==torch['ID'] for i in equipped['worn']),equipped
    m=cart_menu(cart)
    cmd=next(r['Command'] for r in m['rows'] if r['Command'].startswith('TouchTorch|') and cart['ID'] in r['Command'])
    choose(m,cmd)
    fire=state('fire-chars-harness')
    assert owned_cart(fire)['burning']>0 and owned_cart(fire)['charred'] and not owned_cart(fire)['cut']
    assert not [i for i in fire['pack'] if i['BlueprintName']=='CuredLeatherOffcut']
    m=cart_menu(cart)
    (ROOT/'burning-cart-actions.json').write_text(json.dumps(m,indent=2)+'\n')
    assert any(r['Command'].startswith('CookAt|') and cart['ID'] in r['Command'] and not r['IsDisabled'] for r in m['rows'])
    assert not any(r['Display']=='Cut one leather offcut' for r in m['rows'])
    cmd=next(r['Command'] for r in m['rows'] if r['Command'].startswith('DouseWorld|') and cart['ID'] in r['Command'])
    choose(m,cmd)
    wet=state('doused-charred-harness')
    assert owned_cart(wet)['burning'] is None and owned_cart(wet)['charred'] and not owned_cart(wet)['cut']
    assert next(i for i in wet['pack'] if i['ID']=='9873')['volume']==11
    m=cart_menu(cart)
    assert not any(r['Display']=='Cut one leather offcut' for r in m['rows'])
    choose(m,'Examine')
    reader=call('reader-full','reader-after-dousing')
    assert any('The harness has burned through' in s['Text'] for s in reader['sections']),reader
    snap('05-doused-harness')
    back_out()
    keep('CharredAfterDousing')
finally:
    stop('burn')
fork_saved('CharredAfterDousing')
try:
    fresh=state('fresh-charred-continue')
    for k in ('zone','x','y','tick','hp','drams','pack','worn'):
        assert fresh[k]==wet[k],(k,fresh[k],wet[k])
    assert sorted(fresh['wayGoods'],key=lambda e:e['ID'])==sorted(wet['wayGoods'],key=lambda e:e['ID'])
    assert owned_cart(fresh)['charred'] and not owned_cart(fresh)['cut'] and owned_cart(fresh)['burning'] is None
finally:
    stop('burn-fresh')
subprocess.run([sys.executable,str(ROOT/'guard-files.py'),'check'],check=True)
