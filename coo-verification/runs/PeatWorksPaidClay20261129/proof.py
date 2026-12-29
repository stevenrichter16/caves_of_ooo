from shed import *


def stop():
    if call('runtime-ready')['owned']:
        call('stop')
        await_ready(lambda state:not state['playing'] and state['root'] is None,55)


def open_controlled():
    start('fork-kitrecovered','fork-receipt',ZONE)
    removed=call('isolate-pursuers','isolated-four-original-pursuers')
    assert len(removed)==4,removed
    prepare()


def block_booking():
    walk(54,6,'stand-southwest-of-the-cutter',minimum_health=6)
    before=observe('ready-at-the-exact-cutter')
    assert before['ready'] and before['buyer']==[55,5] and len(before['contents'])==1,before
    q=by_prefix('PeatClayBook|')
    m=aims(work(55,5,'ressas-clay-quote'),RESSA,q)
    shown=choose(m,q,'02-book-exact-peat-works-clay')
    assert 'walks 2 steps' in shown['Hint'],shown
    back_out()
    booked=observe('booked-without-payment')
    assert booked['order']['phase']=='AwaitingPickup' and booked['order']['Escrow']==16 and booked['order']['Payout']==0,booked
    keys('N'); before_wait=observe('stand-on-agreed-landing')
    assert before_wait['player']==[55,7] and before_wait['contents']==before['contents'],before_wait
    keys('Period','Period','Period'); waiting=observe('actual-occupied-landing-wait')
    assert waiting['buyer']==before_wait['buyer'] and waiting['contents']==before['contents'],waiting
    assert waiting['order']['Payout']==0 and waiting['order']['Escrow']==16 and waiting['drams']==before['drams'],waiting
    # The reserved container's interaction now explains why it will stay put.
    menu=work(56,7,'reserved-shed-box')
    assert any(row['DisabledCode']=='pickup-reserved' for row in menu['rows']),menu
    snap('03-box-stays-while-landing-is-occupied')
    back_out()
    keep('Booked',waiting['tick'])
    stop()


def resume_clear():
    start('fork-booked','restart-booked',ZONE)
    s=observe('native-continue-while-blocked')
    original=json.loads((ROOT/'actual-occupied-landing-wait.json').read_text())['data']['result']
    assert all(s[k]==original[k] for k in ('tick','player','buyer','contents','order','drams','box','reserved')),s
    keys('Y')
    s=observe('player-cleared-loading-point')
    assert s['player']==[54,6],s
    for i in range(7):
        if s['order']['phase']=='Delivered': break
        keys('Period'); s=observe(f'clear-native-walk-{i}')
        if s['order']['phase']=='Returning' and not (ROOT/'archives/Collected/receipt.json').exists():
            assert s['order']['Payout']==16 and s['contents']==[] and s['reserved'] is None,s
            assert s['order']['cargo'] in {unit['ID'] for unit in s['buyerPack']},s
            keep('Collected',s['tick'],'restart-booked')
    assert s['order']['phase']=='Delivered' and s['buyer']==[55,5],s
    keep('Delivered',s['tick'],'restart-booked')
    # The completion helper records the second session's owned root.
    (ROOT/'fork-receipt.json').write_bytes((ROOT/'restart-booked.json').read_bytes())
    complete()
    stop()


def resume_repaired():
    start('fork-repaired','restart-repaired',ZONE)
    s=observe('fresh-continue-after-rig-repair')
    before=json.loads((ROOT/'same-rig-restored.json').read_text())['data']['result']
    assert all(s[k]==before[k] for k in ('tick','player','buyer','contents','order','drams','rig','box','pack')),s
    stop()

if __name__=='__main__':
    for step in sys.argv[1:]:globals()[step]()
