from caravan_helpers import *
from start import start
import shutil

ZONE='Overworld.11.10.0'
GAME='c6079358f8fc4e4d83fd8416612932e3'
DIRECTIONS={
    (-1,-1):'Numpad7',(0,-1):'UpArrow',(1,-1):'Numpad9',
    (-1,0):'LeftArrow',(1,0):'RightArrow',
    (-1,1):'Numpad1',(0,1):'DownArrow',(1,1):'Numpad3',
}
BOOK='GleanersClayBook:'
CANCEL='GleanersClayCancel:'
PAY='GleanersClayPayout:'

def state(label):
    value=call('buyer-state',label)
    print(label,{k:value[k] for k in ('tick','x','y','bx','by','phase','Budget','Escrow','Payout','drams','HasPickupStance','PickupX','PickupY','holder','Note')},flush=True)
    return value

def direction(before,after):
    return DIRECTIONS[(after[0]-before[0],after[1]-before[1])]

def action(m,prefix,pick=True):
    target=next((i for i,r in enumerate(m['rows']) if r['Command'].startswith(prefix) and not r['IsDisabled']),None)
    assert target is not None,m
    delta=target-m['cursor']
    if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
    if pick: keys('Enter')
    return m['rows'][target]

def menu(s,label):
    keys('C',direction((s['x'], s['y']), (s['postX'],s['postY'])))
    m=call('world-actions')
    has_service=any(row['Command'].startswith(('GleanersClay','LocalPorter') ) for row in m['rows'])
    if not has_service and any(row['Command']=='PickCell' for row in m['rows']):
        action(m,'PickCell')
        m=call('world-actions')
    if any(row['Command']==f"PickTarget:{s['post']}" for row in m['rows']):
        action(m,f"PickTarget:{s['post']}")
    m=call('world-actions',label)
    assert m['target']==s['post'],m
    return m

def capture(label):
    p=ROOT/'screens/current.png'
    p.unlink(missing_ok=True)
    call('capture')
    for _ in range(32):
        if p.is_file() and p.stat().st_size>0:
            time.sleep(.15)
            shutil.copyfile(p,ROOT/'screens'/f'{label}.png')
            return
        time.sleep(.18)
    raise RuntimeError(f'Missing native capture for {label}')

def archive(label, source):
    keys('F5')
    time.sleep(.55)
    subprocess.run([sys.executable,'archive.py',label,source+'.json',GAME],cwd=ROOT,check=True,capture_output=True)

def stop():
    if call('runtime-ready')['owned']:
        call('stop')
        await_ready(lambda x:not x['playing'] and x['root'] is None,55)

def assert_same_lot(value,old):
    assert value['box']==old['box'] and value['contained']==old['contained'] and value['stock']==old['stock'], value

def position(stage):
    return stage['x'],stage['y']

def worker(stage):
    return stage['bx'],stage['by']

def first():
    start('fork-archive','fresh-start',ZONE)
    old=state('legacy-loaded')
    assert old['tick']==1070 and old['phase']=='Collecting' and not old['HasPickupStance'] and old['Escrow']==16,old
    action(menu(old,'old-order-menu'),CANCEL)
    back_out()
    opened=state('legacy-cancelled')
    assert opened['Budget']==16 and opened['Escrow']==0 and opened['tick']==old['tick'],opened
    assert_same_lot(opened,old)
    offer=menu(opened,'new-quote-menu')
    row=action(offer,BOOK,pick=False)
    assert 'Pickup is' in row['Hint'],row
    stance=tuple(map(int,row['Command'].split('|')[-2:]))
    capture('01-exact-booking-quote')
    keys('Enter')
    back_out()
    booked=state('exact-booked')
    assert booked['phase']=='Collecting' and booked['Escrow']==16 and booked['HasPickupStance'],booked
    assert (booked['PickupX'],booked['PickupY'])==stance and booked['drams']==old['drams'],booked
    keys(direction(position(booked),stance), 'Period','Period','Period','Period','Period','Period')
    blocked=state('landing-occupied')
    assert position(blocked)==stance and blocked['Note']=='The agreed loading spot is blocked.',blocked
    assert blocked['Escrow']==16 and blocked['Payout']==0 and blocked['holder']==None,blocked
    assert_same_lot(blocked,old)
    m=menu(blocked,'blocked-menu')
    assert not any(row['Command'].startswith(PAY) for row in m['rows']),m
    action(m,'Examine')
    doc=call('read-ui','blocked-marker-examine')
    assert doc['open'] and any('agreed loading spot is blocked' in section['Text'] for section in doc['sections']), doc
    for page in range(doc['count']):
        if 'agreed loading spot is blocked' in ' '.join(doc['lines']).lower(): break
        keys('RightArrow')
        doc=call('read-ui','blocked-marker-visible')
    capture('02-loading-spot-occupied')
    back_out()
    archive('Blocked','fresh-start')
    stop()

def finish():
    start('fork-fresh','fresh-start-continued',ZONE)
    before=state('occupied-after-continue')
    then=json.loads((ROOT/'landing-occupied.json').read_text())['data']['result']
    for key in ('tick','x','y','bx','by','Escrow','Payout','box','contained','OrderID','PickupX','PickupY','Note','drams','hp'):
        assert before[key]==then[key],(key,before[key],then[key])
    alternate=call('alternate-landing','reachable-other-square')
    assert alternate['available'] and alternate['boundAlternative']!=alternate['bound'],alternate
    keys('Period','Period','Period')
    waiting=state('still-waiting-at-the-same-spot')
    assert worker(waiting)==worker(before) and waiting['Escrow']==16 and waiting['Payout']==0 and waiting['holder']==None,waiting
    unblocked=(28,19)
    keys(direction(position(waiting),unblocked))
    open_ground=state('traveler-steps-aside')
    assert position(open_ground)==unblocked and open_ground['Escrow']==16,open_ground
    stance=(before['PickupX'],before['PickupY'])
    s=open_ground
    for i in range(40):
        if s['phase']=='Carrying': break
        further=max(abs(worker(s)[0]-stance[0]),abs(worker(s)[1]-stance[1]))
        keys(*(['Period']*(4 if further>=10 else 2 if further>=6 else 1)))
        s=state(f'walk-to-exact-loading-{i:02d}')
        if s['phase']=='Collecting':
            assert s['Payout']==0 and s['Escrow']==16,s
        elif s['phase']=='Failed':
            raise RuntimeError(s)
    assert s['phase']=='Carrying' and worker(s)==stance and s['holder']==s['buyer'] and s['Payout']==16 and s['Escrow']==0,s
    assert_same_lot(s,before)
    m=menu(s,'payment-at-the-post')
    action(m,PAY,pick=False)
    capture('03-payment-after-exact-pickup')
    keys('Enter')
    back_out()
    payout=state('seller-paid-once')
    assert payout['drams']==before['drams']+16 and payout['Payout']==0 and payout['holder']==s['buyer'],payout
    m=menu(payout,'settled-post-menu')
    assert not any(row['Command'].startswith(PAY) for row in m['rows']),m
    back_out()
    arrived=payout
    for i in range(14):
        if arrived['phase']=='Delivered': break
        keys(*(['Period']*5))
        arrived=state(f'return-with-exact-load-{i:02d}')
    assert arrived['phase']=='Delivered' and worker(arrived)==(arrived['HomeX'],arrived['HomeY']),arrived
    assert_same_lot(arrived,before)
    assert arrived['holder']==arrived['buyer'] and arrived['Payout']==0 and arrived['drams']==payout['drams'],arrived
    archive('Delivered','fresh-start-continued')
    stop()

def target_menu(key,target,prefix,label):
    keys('C',key)
    m=call('world-actions')
    if not any(r['Command'].startswith(prefix) for r in m['rows']) and any(r['Command']=='PickCell' for r in m['rows']):
        action(m,'PickCell')
        m=call('world-actions')
    if any(r['Command']==f'PickTarget:{target}' for r in m['rows']):
        action(m,f'PickTarget:{target}')
    return call('world-actions',label)

def repair():
    from walk import walk
    start('fork-delivered','delivery-start',ZONE)
    delivered=state('delivered-cargo-continued')
    assert delivered['phase']=='Delivered' and delivered['holder']==delivered['buyer'] and delivered['Payout']==0,delivered
    walk(40,7,'walk-to-the-well')
    before=state('traveler-arrives-at-well')
    for i in range(10):
        if worker(before)==(40,8): break
        assert before['phase']=='Delivered' and before['holder']==before['buyer'] and before['buyerHP']>0,before
        keys('Period','Period','Period')
        before=state(f'wait-for-the-steward-to-return-{i:02d}')
    assert before['phase']=='Delivered' and worker(before)==(40,8),before
    m=target_menu('DownArrow',before['buyer'],'GleanersClayRelease:','exact-handover-menu')
    action(m,'GleanersClayRelease:')
    back_out()
    handover=state('traveler-receives-both-measures')
    ids={item['ID'] for item in handover['inventory']}
    assert {before['stock'],before['cargo']}<=ids and handover['contained']==[],handover
    m=target_menu('Numpad3',handover['well'],'RepairObject','repair-exact-well-menu')
    action(m,'RepairObject')
    back_out()
    repaired=state('well-restored-with-the-purchased-clay')
    remaining={item['ID'] for item in repaired['inventory']}
    assert repaired['wellReady'] and {before['stock'],before['cargo']}.isdisjoint(remaining),repaired
    m=target_menu('Numpad3',handover['well'],'Drink','repaired-well-menu')
    capture('04-well-uses-the-paid-clay')
    back_out()
    archive('Repaired','delivery-start')
    stop()

if __name__=='__main__':
    try:
        {'first':first,'finish':finish,'repair':repair}[sys.argv[1]]()
    finally:
        stop()
