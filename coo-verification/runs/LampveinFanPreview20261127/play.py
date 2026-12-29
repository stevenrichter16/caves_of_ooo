from routes import *
from walk import walk, DIRECTIONS

def select_world(predicate):
    menu=call('world-actions')
    count=len(menu['rows'])
    chosen=next(i for i,row in enumerate(menu['rows']) if predicate(row))
    current=next(i for i,row in enumerate(menu['rows']) if row['Display']==menu['selected'])
    if chosen!=current: batch('DownArrow' if chosen>current else 'UpArrow',abs(current-chosen))
    if call('world-actions')['selected']!=menu['rows'][chosen]['Display']: raise RuntimeError(menu)
    keys('Enter')
    return menu['rows'][chosen]

def dialogue_select(fragment):
    menu=call('dialogue')
    index=next(i for i,choice in enumerate(menu['choices']) if fragment.lower() in choice.lower())
    if index!=menu['cursor']: batch('DownArrow' if index>menu['cursor'] else 'UpArrow',abs(index-menu['cursor']))
    if call('dialogue')['revealing']: keys('Enter','Enter')
    else: keys('Enter')

def target_actor(identity,label):
    for attempt in range(5):
        r=call('objects')
        actor=next(entity for entity in r['relevant'] if entity['ID']==identity)
        g=call('grid')
        x,y=actor['x'],actor['y']
        adjacent=[(x-dx,y-dy,k) for dx,dy,k in DIRECTIONS if (0<=x-dx<len(g['rows'][0]) and 0<=y-dy<len(g['rows']) and g['rows'][y-dy][x-dx] not in '#!VF~')]
        adjacent.sort(key=lambda p:max(abs(g['x']-p[0]),abs(g['y']-p[1])))
        to=adjacent[0]
        if (g['x'],g['y'])==(to[0],to[1]):
            keys('C',to[2])
            menu=call('world-actions',label+'-menu')
            if any('chat' in r['Display'].lower() for r in menu['rows']): return menu
            keys('Escape')
        else:
            try: walk(to[0],to[1],label+'-'+str(attempt))
            except RuntimeError as error:
                if not error.args or not isinstance(error.args[0],tuple) or error.args[0][0]!='no path': raise
    raise RuntimeError(('actor moved',identity,label))

def select_item(fragment):
    menu=call('action-popup')
    target=next(i for i,row in enumerate(menu['actions']) if fragment in row)
    if menu['cursor']!=target: batch('DownArrow' if target>menu['cursor'] else 'UpArrow',abs(target-menu['cursor']))
    assert call('action-popup')['cursor']==target
    keys('Enter')

def probe(x,y,label):
    code=(ROOT/'tile-template.cs').read_text().replace('PROBE_X',str(int(x))).replace('PROBE_Y',str(int(y)))
    (ROOT/'tile.cs').write_text(code)
    r=call('tile',label)
    print(label,{k:r[k] for k in ('zone','x','y','tick','hp','mode','effects','target','load')},flush=True)
    return r

def capture(label):
    if not all(c.isalnum() or c=='-' for c in label): raise ValueError(label)
    path=ROOT/'screens'/f'{label}.png'
    (ROOT/'capture.cs').write_text('if(!EditorApplication.isPlaying) throw new InvalidOperationException("Not playing"); UnityEngine.ScreenCapture.CaptureScreenshot('+json.dumps(str(path))+'); return true;')
    call('capture')

def travel_map(x,y,label):
    state=call('current')
    if state['zone']!='WorldMap':
        keys('LeftShift+Comma')
        state=current(label+'-map',zone='WorldMap')
    for attempt in range(5):
        if state['x']!=x:
            batch('RightArrow' if state['x']<x else 'LeftArrow',abs(state['x']-x))
            state=call('current')
        if state['y']!=y:
            batch('DownArrow' if state['y']<y else 'UpArrow',abs(state['y']-y))
            state=call('current')
        if (state['x'],state['y'])==(x,y): break
    current(label+'-atlas',zone='WorldMap',x=x,y=y)
    keys('LeftShift+Period')
    return current(label+'-arrival')

def take_save(label,state,receipt='start-checkpoint-receipt'):
    assert state['mode']=='Normal',state
    keys('F5')
    live=Path(json.loads((ROOT/f'{receipt}.json').read_text())['data']['result']['target'])/'Quick.json'
    for _ in range(25):
        try:
            now=json.loads(live.read_text())
            if now.get('Turn')==state['tick'] and now.get('ActiveZoneID')==state['zone']: break
        except (OSError,ValueError):
            pass
        time.sleep(.15)
    checkpoint=archive(label,receipt)
    m=json.loads((checkpoint/'Quick.json').read_text())
    assert m['Turn']==state['tick'] and m['ActiveZoneID']==state['zone'],m
    return checkpoint

def start_checkpoint(label):
    import re
    matches=list((ROOT.parent.parent/'checkpoints'/ROOT.name/label).glob('*/Quick.json'))
    assert len(matches)==1,matches
    template=(ROOT/'start-trade.cs').read_text()
    code=re.sub(r'string checkpoint="[^"]+";', lambda m:'string checkpoint='+json.dumps(str(matches[0].parent))+';', template, count=1)
    (ROOT/'start-checkpoint.cs').write_text(code)
    return start('start-checkpoint')
