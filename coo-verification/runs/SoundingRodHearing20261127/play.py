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

def select_item(fragment):
    menu=call('action-popup')
    target=next(i for i,row in enumerate(menu['actions']) if fragment in row)
    if menu['cursor']!=target: batch('DownArrow' if target>menu['cursor'] else 'UpArrow',abs(target-menu['cursor']))
    assert call('action-popup')['cursor']==target
    keys('Enter')

def capture(label):
    if not all(c.isalnum() or c=='-' for c in label): raise ValueError(label)
    path=ROOT/'screens'/f'{label}.png'
    (ROOT/'capture.cs').write_text('if(!EditorApplication.isPlaying) throw new InvalidOperationException("Not playing"); UnityEngine.ScreenCapture.CaptureScreenshot('+json.dumps(str(path))+'); return true;')
    call('capture')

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
    template=(ROOT/'start-controlled.cs').read_text()
    code=re.sub(r'string checkpoint="[^"]+";', lambda m:'string checkpoint='+json.dumps(str(matches[0].parent))+';', template, count=1)
    (ROOT/'start-checkpoint.cs').write_text(code)
    return start('start-checkpoint')
