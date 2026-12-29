from paid import *


def keep(name, tick, receipt='fork-receipt'):
    back_out()
    keys('F5')
    root=Path(json.loads((ROOT/f'{receipt}.json').read_text())['data']['result']['root'])
    for _ in range(22):
        meta=json.loads((root/GAME/'Quick.json').read_text())
        if meta['Turn']==tick:
            break
        time.sleep(.3)
    assert meta['Turn']==tick,meta
    subprocess.run([sys.executable,'archive.py',name,receipt+'.json',GAME],check=True,capture_output=True)


def book():
    back_out()
    walk(55,4,'approach-cutter-from-the-north',minimum_health=18)
    s=observe('ready-at-the-exact-cutter')
    assert s['ready'] and s['contents'] and s['buyer']==[55,5],s
    q=by_prefix('PeatClayBook|')
    m=aims(work(55,5,'ressas-clay-quote'),RESSA,q)
    choose(m,q,'02-book-exact-peat-works-clay')
    back_out()
    order=observe('booked-without-payment')
    assert order['order']['phase']=='AwaitingPickup' and order['order']['Escrow']==16 and order['order']['Payout']==0,order
    assert order['contents']==s['contents'] and order['box']==s['box'] and order['drams']==s['drams'],order
    keep('Booked',order['tick'])
    print('Saved exact pending order:',order['order'],flush=True)


def travel():
    back_out()
    s=observe('before-actual-cutter-walk')
    assert s['order'] and s['order']['phase'] in ('AwaitingPickup','Returning'),s
    if s['player']!=[56,4]:walk(56,4,'keep-traveler-clear-of-home',minimum_health=18)
    st=observe('safe-wait-start')
    seen={st['order']['phase']}
    for i in range(25):
        keys('Period','Period','Period','Period')
        st=observe(f'buyer-turns-{i:02}')
        assert st['hp']>=18 and st['order'] is not None,st
        phase=st['order']['phase']
        if phase not in seen:
            seen.add(phase)
            if phase=='Returning':
                assert st['order']['Payout']==16 and st['order']['Escrow']==0 and st['contents']==[],st
                assert st['reserved'] is None and st['order']['cargo'] in {item['ID'] for item in st['buyerPack']},st
                keep('Collected',st['tick'])
        if phase=='Delivered':
            assert st['buyer']==[55,5] and st['rig']['repaired'] is False,st
            keep('Delivered',st['tick'])
            return
        assert phase in ('AwaitingPickup','Returning'),st
    raise RuntimeError(f'Ressa did not return: {st}')


def complete():
    s=observe('at-ready-handover')
    assert s['order']['phase']=='Delivered' and s['buyer']==[55,5],s
    walk(55,4,'return-to-the-buyer',minimum_health=18)
    q=by_prefix('PeatClayPayout|')
    choose(aims(work(55,5,'collect-exact-payment'),RESSA,q),q,'03-collect-clay-payment')
    back_out()
    paid=observe('native-exact-payout')
    assert paid['drams']==s['drams']+16 and paid['order']['Payout']==0,paid
    q=by_prefix('PeatClayHandover|')
    choose(aims(work(55,5,'take-repair-stock'),RESSA,q),q)
    back_out()
    hand=observe('handed-exact-two-measures')
    assert hand['order']['phase']=='HandedOver',hand
    assert {s['order']['cargo'],s['order']['stock']}.issubset({i['ID'] for i in hand['pack']}),hand
    choose(aims(work(56,5,'repair-exact-rig'),s['rig']['ID'],'RepairObject'),'RepairObject','04-repair-the-same-rig')
    back_out()
    repaired=observe('same-rig-restored')
    assert repaired['rig']['repaired'] and repaired['drams']==paid['drams'],repaired
    assert not {s['order']['cargo'],s['order']['stock']}.intersection({i['ID'] for i in repaired['pack']}),repaired
    keep('Repaired',repaired['tick'])

if __name__=='__main__':
    for stage in sys.argv[1:]:
        globals()[stage]()
