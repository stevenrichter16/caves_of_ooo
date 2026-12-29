from play_helpers import *
import shutil

def view(receipt=None):
    return call('world-heading',receipt)

def pick(menu, command):
    assert menu['open'],menu
    rows=[(r['Command'],r['IsDisabled']) for r in menu['rows']]
    start=next(i for i,(c,_) in enumerate(rows) if c==menu['selected'])
    end=next(i for i,(c,disabled) in enumerate(rows) if c==command and not disabled)
    count=end-start
    if count: keys(*(['DownArrow' if count>0 else 'UpArrow']*abs(count)))
    assert view()['selected']==command,(command,view())

def screenshot(name):
    file=Path(call('capture')['file'])
    for _ in range(25):
        if file.is_file() and file.stat().st_size>1024:
            shutil.move(file,ROOT/'screens'/name)
            break
        time.sleep(.2)
    else:
        raise RuntimeError('Native screenshot failed')

before=call('bank-state','before-menus')
p=before['deposit']
assert (before['x'],before['y'],before['tick'],before['hp'],p['ID'],p['spent'],p['waters'])==(42,17,1520,32,'12284',False,[]),before
keys('C','DownArrow')
entry=view('tile-entry')
assert entry['open'] and 'soot gremlin' in entry['title'].lower(),entry
pick(entry,'PickCell');keys('Enter')
picker=view('target-picker')
assert picker['picker'] and 'settling pocket' in ' '.join(r['Display'] for r in picker['rows']).lower(),picker
pick(picker,'PickTarget:'+p['ID']);keys('Enter')
target=view('selected-pocket')
assert target['target']==p['ID'] and target['title']=='You see the settling pocket.' and not target['pile'] and not target['picker'],target
pick(target,'GatherSillBankGravel')
screenshot('02-selected-pocket.png')
keys('F1')
reader=view('details')
assert reader['reader'] and 'whole bank gravel' in reader['reader'].lower() and 'coarse stones' in reader['reader'].lower(),reader
screenshot('03-pocket-details.png')
keys('Escape')
restored=view('returned-pocket')
assert restored['title']==target['title'] and restored['target']==target['target'] and restored['selected']=='GatherSillBankGravel',restored
pick(restored,'PickCell');keys('Enter')
back=view('returned-picker')
assert back['picker'] and back['title']==picker['title'] and back['rows']==picker['rows'],back
other=next(m['Command'] for m in back['rows'] if 'soot gremlin' in m['Display'].lower())
pick(back,other);keys('Enter')
gremlin=view('selected-gremlin')
assert 'soot gremlin.' in gremlin['title'].lower() and '[HP ' in gremlin['title'] and not gremlin['picker'],gremlin
screenshot('04-selected-creature.png')
keys('Escape')
after=call('bank-state','after-menus')
for key in ('zone','x','y','tick','hp','purse','deposit','stock','well'):
    assert before[key]==after[key],(key,before[key],after[key])
print('Title checks complete at',after['tick'],after['hp'],flush=True)
