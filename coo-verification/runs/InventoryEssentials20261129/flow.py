from play import *
import shutil

RAW='f9aafc2806f34b5c81d1f11c52160e38'
FIRE='2137'

def input_list(*values):
    subprocess.run([sys.executable,str(ROOT/'key.py'),*values],check=True,capture_output=True,text=True)
    time.sleep((len(values)-1)*.21+.35)
    for _ in range(24):
        if not call('key-job'):return
        time.sleep(.25)
    raise RuntimeError('Key job still pending')

def boot(tick):
    await_ready(lambda s:s['playing'] and s['owned'] and s['player'] is not None and not s['compiling'],30)
    call('setup');call('input-playtest')
    assert call('boot-state')['boot']
    keys('C')
    for _ in range(20):
        s=call('snapshot')
        if s.get('tick')==tick:return s
        time.sleep(.25)
    raise RuntimeError(s)

def snapshot(name,**expected):
    r=call('snapshot',name)
    for k,v in expected.items():
        assert r[k]==v,(name,k,r[k],v)
    print(name,r['zone'],(r['x'],r['y']),r['tick'],r['hp'],r['fish'],
          [(f['ID'],round(f['temperature'] or 0,1),f['fuel'],f['ready']) for f in r['fires'] if f['nearby']],flush=True)
    return r

def visible_guide(name,expected,screenshot=None):
    keys('F1')
    reader=call('reader-full',name)
    assert reader['open'] and reader['blueprint']=='LakePerch' and any(expected.lower() in section['Text'].lower() for section in reader['sections']),reader
    if screenshot: capture_to(screenshot)
    keys('Escape')
    return reader

def open_picked_fish():
    keys('I')
    r=call('action-popup')
    if r['panel']==0: keys('Tab')
    if r.get('query')!='perch':
        input_list('Slash','P','E','R','C','H','Enter')

def raw_popup(name):
    keys('Enter')
    r=call('action-popup',name)
    assert r['subject']==RAW,r
    return r

def normal():
    for _ in range(6):
        if call('current')['mode']=='Normal':return
        keys('Escape')
    raise RuntimeError('Inventory did not close')

def capture_to(label):
    (ROOT/'screens/current.png').unlink(missing_ok=True)
    call('capture')
    for _ in range(15):
        if (ROOT/'screens/current.png').is_file():break
        time.sleep(.2)
    shutil.copy2(ROOT/'screens/current.png', ROOT/'screens'/f'{label}.png')

def save(label,receipt):
    keys('F5')
    expected=call('current')
    target=Path(json.loads((ROOT/receipt).read_text())['data']['result']['target'])
    for _ in range(35):
        try:
            meta=json.loads((target/'Quick.json').read_text())
            if (meta.get('Turn'),meta.get('ActiveZoneID'))==(expected['tick'],expected['zone']):break
        except (OSError,ValueError):pass
        time.sleep(.15)
    else: raise RuntimeError(f'Quick save at {expected["tick"]} was not committed.')
    subprocess.run(['python3',str(ROOT/'archive.py'),label,receipt],check=True,capture_output=True)
    return expected

def shutdown(name):
    call('stop',name+'-stop')
    for _ in range(25):
        s=call('final-environment',name+'-environment')
        if not s['playing'] and not s['changing'] and s['saveRoot'] is None:return
        time.sleep(.25)
    raise RuntimeError(s)
