from emit import *
from ore_reader import inventory_search,close_inventory

def fresh(label):
    start_checkpoint(label)
    call('input-playtest')
    return observe(label+'-fresh')

def leave(label):
    call('stop',label)
    await_ready(lambda s:not s['playing'] and not s['compiling'])

def attempt():
    call('refresh','exact-owner-refresh')
    time.sleep(2)
    await_ready(lambda s:not s['playing'] and not s['compiling'],attempts=40)
    before=fresh('Thick')
    assert before['tick']==7120 and before['hp']==33
    exact=next(c for c in before['gas'] if c['creator']=='11384' and c['x']==44 and c['y']==12)
    assert exact['Density']==60,exact
    inventory_search('bellows')
    keys('F1')
    reader=call('reader-full','thick-bellows-reader')
    text=' '.join(line['Text'] for line in reader['sections'])
    assert reader['blueprint']=='HandBellows' and 'too thick for the bellows' in text,text
    capture('02-thick-reader')
    close_inventory()
    same=observe('after-reader')
    assert same['gas']==before['gas'] and same['tick']==before['tick'] and same['hp']==before['hp'],same
    keys('C','RightArrow')
    rows=call('world-actions','thick-final-menu')
    assert any(r['DisabledCode']=='cloud-too-thick' and r['Hint']==r['DisabledReason'] for r in rows['rows']),rows
    capture('03-dense-final')
    if any(r['Command']=='DouseWorld|11384' for r in rows['rows']):
        select_world(lambda row:row['Command']=='DouseWorld|11384')
        observe('source-doused')
    else:
        keys('Escape')
    return exact['ID']

def scan_for_push(preferred):
    for n in range(18):
        a=observe('gas-thinning-'+str(n))
        assert a['mode']=='Normal' and a['hp']>18,a
        standing=[g for g in a['gas'] if (g['x'],g['y'])==(a['x'],a['y'])]
        if standing:
            keys('LeftArrow')
            continue
        candidates=[g for g in a['gas'] if g['creator']=='11384' and g['visible']
          and 8<=g['Density']<=40 and abs(g['x']-a['x'])+abs(g['y']-a['y'])==1]
        candidates.sort(key=lambda g:(g['ID']!=preferred,-g['Density']))
        for g in candidates:
            k=next(key for x,y,key in DIRECTIONS[:4] if (x,y)==(g['x']-a['x'],g['y']-a['y']))
            keys('C',k)
            w=call('world-actions','eligible-push-'+str(n))
            row=next((r for r in w['rows'] if r['Command'].startswith('PushGas|'+g['ID']+'|')),None)
            if row is None:
                keys('Escape')
                continue
            capture('04-thin-offer')
            one=select_world(lambda r:r['Command']==row['Command'])
            b=observe('after-push')
            moved=call('push-trace','gas-publish-trace')
            print('selected',one,'trace',moved,flush=True)
            assert b['tick']>a['tick'] and b['bellows']==a['bellows'],b
            assert any('push the cloud aside' in line.lower() for line in b['log']),b['log']
            capture('05-pushed')
            take_save('Pushed',b)
            leave('before-pushed-continue')
            new=fresh('Pushed')
            assert all(new[k]==b[k] for k in ('tick','hp','x','y','bellows','burning','heat','statuses')),new
            assert sorted(new['gas'],key=lambda g:g['ID'])==sorted(b['gas'],key=lambda g:g['ID']),new
            return
        keys('Period')
    raise RuntimeError('No adjacent playable thin cloud in natural interval')

if __name__=='__main__':
    preferred=attempt()
    scan_for_push(preferred)
    leave('final-play-cleanup')
    print(call('final-environment','bellows-editor-restored'),flush=True)
