from play_helpers import *
from caravan_helpers import choose, keep, back_out
from importlib.machinery import SourceFileLoader
snap=SourceFileLoader('media',str(ROOT/'caravan-media.py')).load_module().snap

def state(label):
    s=call('cart-state',label)
    print(label,s['zone'],s['x'],s['y'],s['tick'],s['hp'],[(c['ID'],c['cut'],c['charred'],c['hp'],c['burning']) for c in s['carts']],flush=True)
    return s

def owned_cart(s):
    return next(c for c in s['carts'] if c['cut'] is not None)

def pack_open(ident):
    if call('current')['mode']=='Normal':
        keys('I','Tab')
    pos=call('pack-cursor')
    assert pos['panel']==1,pos
    choices=[i for i,r in enumerate(pos['rows']) if r['id'] is not None]
    target=next(i for i in choices if pos['rows'][i]['id']==ident)
    delta=choices.index(target)-choices.index(pos['cursor'])
    if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
    pos=call('pack-cursor')
    assert pos['rows'][pos['cursor']]['id']==ident,pos
    keys('Enter')

def select_item(command):
    view=call('pack-cursor')
    idx=next(i for i,r in enumerate(view['actions']) if r['command']==command)
    delta=idx-view['popupCursor']
    if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
    assert call('pack-cursor')['popupCursor']==idx
    keys('Enter')

def cart_menu(cart):
    s=call('current')
    assert (s['x']+1,s['y'])==(cart['X'],cart['Y']),s
    keys('C','RightArrow')
    m=call('world-actions')
    while any(r['Command'] in ('PickTarget:'+cart['ID'],'PickCell') for r in m['rows']):
        if any(r['Display']=='examine' and r['Command']=='Examine' for r in m['rows']): break
        expected='PickTarget:'+cart['ID']
        choose(m,expected if any(r['Command']==expected for r in m['rows']) else 'PickCell')
        m=call('world-actions')
    return m

def fork_saved(label):
    import hashlib
    base=json.loads((ROOT/'source-pin.json').read_text())
    manifest=json.loads((ROOT/'archives'/label/'receipt.json').read_text())
    for name,digest in manifest['files'].items():
        assert hashlib.sha256((Path(manifest['archive'])/name).read_bytes()).hexdigest()==digest
    assert manifest['game']==Path(base['checkpoint']).name
    new=ROOT/('fork-'+label+'.cs')
    new.write_text((ROOT/'fork-wayfarer.cs').read_text().replace(base['checkpoint'],manifest['archive']))
    subprocess.run([sys.executable,str(ROOT/'start-private.py'),new.stem],check=True)

def stop(label):
    call('stop',label+'-stop')
    await_ready(lambda s:not s['playing'] and s['root']==None,50)
