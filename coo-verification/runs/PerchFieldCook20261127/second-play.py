from flow import *

def fork(label):
    with (ROOT / f'{label.lower()}-fork-receipt.json').open('w') as file:
        subprocess.run([sys.executable,str(ROOT/'fork.py'),label],check=True,stdout=file)

def archived_tick(label):
    proof=json.loads((ROOT/'archives'/label/'receipt.json').read_text())
    return json.loads((Path(proof['archive'])/'Quick.json').read_text())['Turn']

fork('Roasted')
try:
    tick=archived_tick('Roasted')
    boot(tick)
    s=snapshot('roast-continue',tick=tick,hp=40)
    expected=json.loads((ROOT/'just-cooked.json').read_text())['data']['result']['fish']
    assert s['fish']==expected,s
    open_picked_fish()
    keys('F1')
    r=call('reader-full','roast-reader')
    assert r['open'] and r['blueprint']=='RoastedLakePerch',r
    assert any('2d4+2' in section['Text'] for section in r['sections']),r
    capture_to('03-roast-after-continue')
finally:
    shutdown('roast-reload')

fork('AtReadyFire')
try:
    tick=archived_tick('AtReadyFire')
    boot(tick)
    start=snapshot('cold-fork-start',tick=tick,hp=40)
    f=next(f for f in start['fires'] if f['ID']==FIRE)
    assert f['nearby'] and f['ready'] and f['FiniteCooking'],f
    for attempt in range(7):
        batch('Period',15)
        cold=snapshot(f'ordinary-cooling-{attempt+1}',hp=40)
        f=next(f for f in cold['fires'] if f['ID']==FIRE)
        assert f['nearby'] and f['fuel']>0 and cold['fish']==start['fish'],(f,cold)
        if not f['ready'] and f['temperature']<150:break
    else:
        raise RuntimeError((f,cold))
    open_picked_fish()
    visible_guide('cold-guide','No usable fire within reach','04-cold-hearth')
    menu=raw_popup('cold-action')
    assert any('=no_fire' in row for row in menu['actions']),menu
    select_item('cook this stack beside a fire')
    done=snapshot('cold-after-attempt',tick=cold['tick'],hp=40)
    assert done['fish']==start['fish'] and done['fires']==cold['fires'],done
finally:
    shutdown('cold-pass')
