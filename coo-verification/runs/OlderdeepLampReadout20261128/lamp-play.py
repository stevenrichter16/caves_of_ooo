from play_helpers import *
from caravan_helpers import choose,keep,back_out,moves
from importlib.machinery import SourceFileLoader
snap=SourceFileLoader('media',str(ROOT/'caravan-media.py')).load_module().snap
lamp_id='26018'

def mark(label):
    s=call('lamp-state',label)
    print(label,s,flush=True)
    assert s['zone']=='Overworld.4.6.1' and s['lamp']['id']==lamp_id and s['hp']>15,s
    return s

def menu(s):
    p=s['lamp']
    keys('C',moves[(p['x']-s['x'],p['y']-s['y'])])
    for _ in range(4):
        m=call('world-actions')
        if any(r['Command']=='RecoverLamp' for r in m['rows']): return m
        k='PickTarget:'+lamp_id
        choose(m,k if any(r['Command']==k for r in m['rows']) else 'PickCell')
    raise RuntimeError(m)

def pack_target():
    if call('current')['mode']=='Normal': keys('I','Tab')
    pos=call('pack-cursor')
    assert pos['panel']==1,pos
    choices=[i for i,r in enumerate(pos['rows']) if r['id'] is not None]
    target=next(i for i in choices if pos['rows'][i]['id']==lamp_id)
    delta=choices.index(target)-choices.index(pos['cursor'])
    if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
    assert call('pack-cursor')['rows'][target]['id']==lamp_id

def pack_examine(label):
    keys('F1')
    reader=call('reader-full',label+'-reader')
    print(label, reader['lines'],flush=True)
    snap(label)
    keys('Escape')

def choose_pack(action):
    keys('Enter')
    view=call('pack-cursor')
    index=next(i for i,r in enumerate(view['actions']) if r['command']==action)
    delta=index-view['popupCursor']
    if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
    keys('Enter')

def stop(label):
    call('stop',label+'-stop')
    await_ready(lambda s:not s['playing'] and s['root']==None,50)

p=sys.argv[1]
if p=='baseline':
    a=mark('baseline-light-at-entry')
    assert (a['x'],a['y'])==(26,9),a
    keys('Numpad7','Numpad7','Numpad7','LeftArrow','LeftArrow')
    planted=mark('baseline-on-ledge')
    assert (planted['x'],planted['y'])==(21,6) and planted['lamp']['recovered'] is False,planted
    keep('OlderdeepAdjacentLamp')
    m=menu(planted)
    choose(m,'Examine')
    r=call('reader-full','baseline-mounted-reader')
    print('mounted',r['lines'],flush=True)
    snap('baseline-mounted')
    back_out()
    choose(menu(planted),'RecoverLamp')
    packed=mark('baseline-in-pack')
    assert packed['lamp']['packed'] and packed['lamp']['recovered'] and packed['seat']<planted['seat'],packed
    pack_target()
    pack_examine('baseline-packed')
    back_out()
    keep('OlderdeepOriginalRecovered')
    stop('baseline')

def fork_saved(label):
    import hashlib
    base=json.loads((ROOT/'source-pin.json').read_text())['checkpoint']
    manifest=json.loads((ROOT/'archives'/label/'receipt.json').read_text())
    for name,digest in manifest['files'].items():
        assert hashlib.sha256((Path(manifest['archive'])/name).read_bytes()).hexdigest()==digest
    branch='fork-'+label
    (ROOT/(branch+'.cs')).write_text((ROOT/'fork-wayfarer.cs').read_text().replace(base,manifest['archive']))
    subprocess.run([sys.executable,str(ROOT/'start-private.py'),branch],check=True)

def show_page(label,needle):
    for _ in range(8):
        reader=call('reader-full')
        if any(needle.lower() in line.lower() for line in reader['lines']):
            call('reader-full',label+'-reader')
            snap(label)
            return
        keys('RightArrow')
    raise RuntimeError(reader)

if p=='candidate':
    fork_saved('OlderdeepAdjacentLamp')
    s=mark('mounted')
    assert (s['x'],s['y'])==(21,6) and 'Mounted and lighting' in s['lamp']['text'],s
    snap('mounted-ledge')
    choose(menu(s),'Examine')
    show_page('mounted-description','Unhooking')
    back_out()
    choose(menu(s),'RecoverLamp')
    packed=mark('in-pack')
    assert packed['lamp']['packed'] and packed['lamp']['recovered'] and packed['seat']<s['seat'],packed
    assert 'Packed.' in packed['lamp']['text'] and 'can be unhooked' not in packed['lamp']['text'],packed
    snap('packed-ledge')
    pack_target()
    keys('F1')
    show_page('packed-description','Packed.')
    keys('Escape')
    pack_target()
    choose_pack('equip_auto')
    back_out()
    held=mark('held-at-ledge')
    assert held['lamp']['worn'] and 'Held in hand.' in held['lamp']['text'] and held['actorLight']>packed['actorLight'],held
    keys('RightArrow')
    moved=mark('held-moved')
    assert moved['x']==held['x']+1 and moved['lamp']['worn'],moved
    snap('moving-light')
    keep('OlderdeepHeldLamp')
    stop('candidate')
elif p=='fresh':
    fork_saved('OlderdeepHeldLamp')
    s=mark('held-after-continue')
    assert s['lamp']['worn'] and 'Held in hand.' in s['lamp']['text'],s
    keys('I')
    equip=call('equipped-cursor')
    if equip['panel']!=0:
        keys('Tab')
        equip=call('equipped-cursor')
    assert equip['panel']==0,equip
    delta=equip['ids'].index(lamp_id)-equip['cursor']
    if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
    now=call('equipped-cursor')
    assert now['ids'][now['cursor']]==lamp_id,now
    keys('F1')
    show_page('held-description','Held in hand.')
    back_out()
    assert mark('held-read-no-turn')==s
    stop('fresh')
    print(call('final-environment','lamp-final-editor'),flush=True)
