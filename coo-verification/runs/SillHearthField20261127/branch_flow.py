from trade import *
import shutil

def note(label,**expect):
    r=call('snapshot',label)
    for k,v in expect.items():
        assert r[k]==v,(label,k,r[k],v)
    p=r['source']
    print(label,r['zone'],(r['x'],r['y']),r['tick'],r['hp'],r['drams'],f"rain={r['Raining']}",p and (p['ID'],p['visible'],p['spent']),r['items'],flush=True)
    return r

def scene_input():
    await_ready(lambda s:s['playing'] and s['owned'] and not s['compiling'] and s['player'] is not None,35)
    call('focus')
    call('setup')
    call('input-playtest')

def title_new():
    call('prepare-new')
    title=call('boot-state')
    if title['boot'] and not title['picker']:
        keys('N')
        title=call('boot-state')
    if title['picker']:
        keys('Enter')
    assert not call('boot-state')['picker'], 'Starting build picker did not close'

def normal():
    for _ in range(7):
        if call('current')['mode']=='Normal':
            return
        keys('Escape')
    raise RuntimeError('Context still open')

def leave(label):
    call('stop',label+'-stop')
    for _ in range(25):
        s=call('final-environment',label+'-environment')
        if not s['playing'] and not s['changing'] and s['saveRoot'] is None:
            return
        time.sleep(.2)
    raise RuntimeError(s)

def take(label,receipt='start-receipt'):
    keys('F5')
    current_state=call('current')
    proof=json.loads((ROOT/f'{receipt}.json').read_text())['data']['result']
    root=Path(proof['root'])
    for _ in range(35):
        paths=list(root.glob('*/Quick.json'))
        if len(paths)==1:
            try:
                meta=json.loads(paths[0].read_text())
                if (meta['Turn'],meta['ActiveZoneID'])==(current_state['tick'],current_state['zone']):
                    break
            except (OSError,ValueError):
                pass
        time.sleep(.2)
    else:
        raise RuntimeError(('Missing matching Quick save',current_state))
    subprocess.run(['python3',str(ROOT/'archive.py'),label,receipt+'.json'],check=True,capture_output=True)

def snap(label):
    temp=ROOT/'screens/current.png'
    temp.unlink(missing_ok=True)
    call('capture')
    for _ in range(20):
        if temp.exists():
            shutil.copyfile(temp,ROOT/'screens'/f'{label}.png')
            return
        time.sleep(.15)
    raise RuntimeError('capture missing')

def offers(label):
    assert call('current')['mode']=='Normal'
    keys('C','UpArrow')
    return call('world-actions',label)

def purchase_hatchet():
    a=call('objects','tine-market')
    vendor=next(e for e in a['relevant'] if e.get('stock') and any(item['BlueprintName']=='Hatchet' for item in e['stock']))
    rows=target_actor(vendor['ID'],'hatchet-vendor')
    select_world(lambda row:'chat' in row['Display'].lower())
    for attempt in range(3):
        if call('current')['mode']=='TradeOpen':
            break
        m=call('dialogue',f'open-trade-dialogue-{attempt}')
        assert m['open'],m
        target=m['choices'].index("[Let's trade.]")
        if m['cursor']!=target:
            batch('DownArrow' if target>m['cursor'] else 'UpArrow',abs(target-m['cursor']))
        assert call('dialogue')['cursor']==target
        keys('Enter')
    assert call('current')['mode']=='TradeOpen'
    item=trade_select('Hatchet',False)
    s=call('trade-cursor')
    keys('Enter')
    if s['deal']:
        quote=call('trade-cursor','hatchet-quote')
        assert 'pay' in quote['summary'].lower(),quote
        keys('O')
    assert call('trade-cursor')['confirm'], "Expected confirmation"
    keys('Y')
    normal()
    bought=note('hatchet-bought')
    assert any(it['ID']==item['ID'] and it['holder']==bought['actor'] for it in bought['items']),bought
    assert 0<bought['drams']<50,bought

def wait_to(target):
    for _ in range(13):
        s=call('snapshot')
        remaining=target-s['tick']
        if remaining==0:
            return
        assert remaining>0 and remaining%10==0 and s['hp']>=25 and s['mode']=='Normal',s
        batch('Period',min(remaining//10,25))
    raise RuntimeError('Clock did not reach target with ordinary waits')

def use_haul_timber(board):
    keys('I')
    if call('action-popup')['panel']==0:
        keys('Tab')
    keys('Slash','T','I','M','B','E','R','Enter')
    keys('Enter')
    menu=call('action-popup','timber-prepare-menu')
    assert menu['subject']==board['ID'],menu
    select_item('Command=PrepareRecipe|shape_haft')
    normal()

def fork(label):
    target=ROOT/'last-fork.json'
    with target.open('w') as output:
        subprocess.run([sys.executable,str(ROOT/'fork.py'),label],check=True,stdout=output)
    scene_input()
    for _ in range(3):
        if not call('boot-state')['boot']:
            return
        try:
            keys('Enter')
        except RuntimeError:
            wait_for_keys()
    assert not call('boot-state')['boot']
