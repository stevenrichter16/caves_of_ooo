from play import *
from urllib.parse import unquote
import shutil

GAS='gas_marsh-gas_44_12_bae453'

def resume(label):
    with (ROOT/f'{label.lower()}-fork.json').open('w') as output:
        subprocess.run([sys.executable,str(ROOT/'fork.py'),label],stdout=output,check=True)

def boot(tick):
    await_ready(lambda s:s['playing'] and s['owned'] and not s['compiling'],35)
    call('focus')
    call('setup')
    call('input-playtest')
    assert call('boot-state')['boot']
    for attempt in range(4):
        try:
            keys('Enter')
        except RuntimeError:
            wait_for_keys()
        state=call('snapshot')
        modal=call('boot-state')
        if state['tick']==tick and not modal['boot']:
            return state
        if not modal['boot']:
            raise RuntimeError(('unexpected closed Continue',state))
        time.sleep(.4)
    raise RuntimeError(('Continue still pending',state))

def note(label,**expected):
    s=call('snapshot',label)
    for k,v in expected.items():
        assert s[k]==v,(label,k,s[k],v)
    print(label,s['zone'],(s['x'],s['y']),s['tick'],s['hp'],[(g['ID'],g['Density']) for g in s['gas'] if g['visible']][:12],flush=True)
    return s

def select(gas_id, state):
    return next((g for g in state['gas'] if g['ID']==gas_id),None)

def capture_to(label):
    temp=ROOT/'screens/current.png'
    temp.unlink(missing_ok=True)
    call('capture')
    for _ in range(20):
        if temp.exists():
            shutil.copyfile(temp,ROOT/'screens'/f'{label}.png')
            return
        time.sleep(.15)
    raise RuntimeError('capture missing')

def normal():
    for _ in range(7):
        if call('current')['mode']=='Normal':
            return
        keys('Escape')
    raise RuntimeError('still in a menu')

def save(label,source):
    keys('F5')
    current_state=call('current')
    receipt=f'{source.lower()}-fork.json'
    target=Path(json.loads((ROOT/receipt).read_text())['data']['result']['target'])
    for _ in range(30):
        try:
            meta=json.loads((target/'Quick.json').read_text())
            if (meta['Turn'],meta['ActiveZoneID'])==(current_state['tick'],current_state['zone']):
                break
        except (OSError,ValueError):
            pass
        time.sleep(.2)
    else:
        raise RuntimeError('Quick save did not finish')
    subprocess.run(['python3',str(ROOT/'archive.py'),label,receipt],check=True,capture_output=True)

def archived_tick(label):
    info=json.loads((ROOT/'archives'/label/'receipt.json').read_text())
    return json.loads((Path(info['archive'])/'Quick.json').read_text())['Turn']

def leave(label):
    call('stop',label+'-stop')
    for _ in range(25):
        s=call('final-environment',label+'-environment')
        if not s['playing'] and not s['changing'] and s['saveRoot'] is None:
            return
        time.sleep(.2)
    raise RuntimeError(s)

def open_target(state, gas, label):
    delta=gas['x']-state['x'],gas['y']-state['y']
    press='Period' if delta==(0,0) else next((k for dx,dy,k in DIRECTIONS if (dx,dy)==delta),None)
    assert press and gas['visible'],(delta,gas)
    keys('C', press)
    return call('world-actions',label)

def fan_row(menu, gas):
    return next(row for row in menu['rows'] if row['Command'].startswith('FanGas|')
                and unquote(row['Command'].split('|')[6])==gas['ID'])

def highlight(row):
    menu=call('world-actions')
    wanted=next(i for i,r in enumerate(menu['rows']) if r['Command']==row['Command'])
    selected=next(i for i,r in enumerate(menu['rows']) if r['Display']==menu['selected'])
    if wanted!=selected:
        batch('DownArrow' if wanted>selected else 'UpArrow',abs(wanted-selected))
    assert call('world-actions')['selected']==row['Display']

def equip_new_fan():
    keys('I')
    a=call('action-popup')
    if a['panel']==0:
        keys('Tab')
    keys('Slash','L','A','M','P','V','E','I','N','Enter')
    keys('Enter')
    a=call('action-popup','supplied-equip-menu')
    assert a['name']=='lampvein fan',a
    select_item('Command=equip_auto')
    if call('action-popup')['displace']:
        keys('Enter')
    normal()
