from flow import *

def fork(label):
    receipt=label.lower()+'-fork-receipt.json'
    with (ROOT/receipt).open('w') as f:
        subprocess.run([sys.executable,str(ROOT/'fork.py'),label],check=True,stdout=f)
    return receipt

def labels(which, expect, absent=()):
    state=call('overview',which)
    assert state['open'],state
    text=' '.join(' '.join(state['labels']).split()).lower()
    assert all(s.lower() in text for s in expect),state
    assert all(s.lower() not in text for s in absent),state
    return state

def first_page(name, expected):
    keys('F1')
    state=call('read-ui',name)
    text=' '.join(' '.join(state['lines']).split()).lower()
    assert state['open'] and all(s.lower() in text for s in expected),state
    return state

if sys.argv[1]=='cold':
    receipt=fork('Purchased')
    try:
        boot(2900)
        before=snapshot('away-before',tick=2900,hp=40)
        open_picked_fish()
        labels('away-pack',('Eat one unit.', 'Heals 2d4 HP.', 'No usable fire within reach'),('Green-barred','burning object'))
        capture_to('01-raw-perch-pack')
        r=first_page('away-full',('Heals 2d4 HP.', 'No usable fire within reach'))
        assert any(s['Heading']=='Description' and 'Green-barred' in s['Text'] for s in r['sections']),r
        capture_to('02-raw-perch-full')
        normal()
        after=snapshot('away-after',tick=2900,hp=40)
        assert after['fish']==before['fish'] and after['fires']==before['fires']
    finally:
        shutdown('away')
elif sys.argv[1]=='cook':
    receipt=fork('AtReadyFire')
    try:
        boot(3050)
        before=snapshot('hot-before',tick=3050,hp=40)
        assert (before['x'],before['y'])==(41,9) and any(f['ID']==FIRE and f['ready'] for f in before['fires'])
        open_picked_fish()
        labels('hot-pack',('Heals 2d4 HP.', 'Ready to cook.'))
        first_page('hot-full',('Heals 2d4 HP.', 'Ready to cook.'))
        capture_to('03-ready-perch')
        keys('Escape')
        a=raw_popup('hot-cook-action')
        assert any('Command=Cook |' in x and '=no_fire' not in x for x in a['actions']),a
        select_item('cook this stack beside a fire')
        after=snapshot('after-cook',tick=3060,hp=40)
        assert len(after['fish'])==1 and after['fish'][0]['BlueprintName']=='RoastedLakePerch' and after['fish'][0]['count']==1
        normal()
        save('RoastedNow',receipt)
        call('damage-control','damage-control')
        keys('I')
        if call('action-popup')['panel']==0:keys('Tab')
        input_list('Slash','D','A','G','G','E','R','Enter')
        selected=call('pack-cursor','dagger-selected')
        assert selected['rows'][selected['cursor']]['id']=='2721',selected
        labels('dagger-pack',('Needs repair','per penetration'),('Materials needed',))
        capture_to('04-repair-at-a-glance')
        r=first_page('dagger-full',('Needs repair','1 steel blade'))
        assert sum(section['Text'].count('1 steel blade') for section in r['sections'])==1
        capture_to('05-dagger-repair-bill')
        normal()
        snapshot('readers-after',tick=3060,hp=40)
    finally:
        shutdown('cook')
elif sys.argv[1]=='continue':
    fork('RoastedNow')
    try:
        boot(3060)
        s=snapshot('roast-continue',tick=3060,hp=40)
        cooked=json.loads((ROOT/'after-cook.json').read_text())['data']['result']
        assert cooked['fish']==s['fish'] and cooked['fires']==s['fires'],s
        open_picked_fish()
        labels('roasted-pack',('Heals 2d4+2 HP.',),('No usable fire within reach','Needs repair'))
        r=first_page('roasted-full',('Heals 2d4+2 HP.',))
        assert all(s['Heading']!='How to use' for s in r['sections'])
        assert any(s['Heading']=='Description' and 'striped skin' in s['Text'] for s in r['sections'])
        capture_to('06-roasted-after-continue')
        normal()
        snapshot('roasted-after',tick=3060,hp=40)
    finally:
        shutdown('continue')
