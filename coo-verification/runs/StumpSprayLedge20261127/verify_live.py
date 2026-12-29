from play import *
import shutil

def save(label, fork_receipt):
    keys('F5')
    expected=call('current')
    target=Path(json.loads((ROOT/fork_receipt).read_text())['data']['result']['target'])
    for _ in range(25):
        state=json.loads((target/'Quick.json').read_text())
        if (state.get('Turn'),state.get('ActiveZoneID'))==(expected['tick'],expected['zone']):break
        time.sleep(.15)
    else: raise RuntimeError(f'Quick save at {expected["tick"]} was not committed.')
    subprocess.run(['python3',str(ROOT/'archive.py'),label,fork_receipt],check=True,capture_output=True)
    return expected

def captured(label):
    (ROOT/'screens/current.png').unlink(missing_ok=True)
    call('capture')
    for _ in range(12):
        if (ROOT/'screens/current.png').is_file(): break
        time.sleep(.2)
    shutil.copy2(ROOT/'screens/current.png',ROOT/'screens'/f'{label}.png')

def boot(when):
    assert await_ready(lambda s:s['playing'] and s['owned'] and s['player'] is not None and not s['compiling'],30)
    call('setup');call('input-playtest')
    assert call('boot-state')['boot']
    keys('C')
    for _ in range(18):
        s=call('snapshot')
        if s.get('tick')==when: return s
        time.sleep(.25)
    raise RuntimeError(s)

def shutdown(name):
    call('stop',name+'-stop')
    for _ in range(25):
        s=call('final-environment',name+'-environment')
        if not s['playing'] and not s['changing'] and s['saveRoot'] is None: return
        time.sleep(.25)
    raise RuntimeError(s)

if __name__=='__main__':
    try:
        s=boot(4520)
        s=call('snapshot','after-stump')
        before=json.loads((ROOT/'baseline-stump.json').read_text())['data']['result']
        for field in ('zone','seed','x','y','player','tick','hp','clock','flasks'):
            assert s[field]==before[field],field
        for field in ('water','wall','south'):
            assert s['active'][field]['entities']==before['active'][field]['entities'],field
            assert s['active'][field]['state']==before['active'][field]['state'],field
            assert s['active'][field]['blocks']==before['active'][field]['blocks'],field
        assert s['active']['wall']['submittedForeground']['frame']==60,s
        captured('02-raised-rim')
        print('Matched 4520 scene, same exact owners, 40 water, 38 HP, wall frame 30 to 60',flush=True)
        keys('L')
        batch('DownArrow',4)
        look=call('standing','look-wall')
        assert (look['lookX'],look['lookY'])==(41,21),look
        keys('Enter')
        select_world(lambda row:'examine' in row['Display'].lower())
        reader=call('reader-full','wall-reader')
        assert reader['open'] and reader['blueprint']=='TepuiWall',reader
        captured('03-wall-reader')
        for _ in range(4):
            if call('current')['mode']=='Normal':break
            keys('Escape')
        assert call('current')['mode']=='Normal'
        # The original save starts in the water. Leave that pool first.
        for name,key,count,x,y in [
            ('NorthDry','UpArrow',5,41,12),
            ('WestShoulder','LeftArrow',16,25,12),
            ('SouthShoulder','DownArrow',11,25,23),
            ('LowerSide','RightArrow',17,42,23),
        ]:
            batch(key,count)
            r=call('standing','route-'+name)
            print(name,r,flush=True)
            assert (r['x'],r['y'])==(x,y) and not r['pools'] and r['hp']>=15,r
        captured('04-dry-bypass')
        exact=save('DryBypass','after-fork.json')
        print('Saved dry bypass',exact['tick'],exact['hp'],flush=True)
    finally:
        shutdown('after-stump')
