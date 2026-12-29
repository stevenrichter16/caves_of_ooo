from play import *

def observe(label):
    s=call('marsh-state',label)
    print(label,{k:s[k] for k in ('x','y','tick','hp','gas','burning','heat','bellows','statuses','mode')},flush=True)
    return s

def emit():
    call('refresh','asset-refresh')
    time.sleep(2)
    await_ready(lambda s:not s['playing'] and not s['compiling'],attempts=40)
    start('start-brine')
    call('input-playtest')
    s=current('brine-before',zone='Overworld.15.8.0',x=40,y=12,tick=7070,hp=33)
    print(call('supply-bellows','supplied-exact-tool'),flush=True)
    batch('RightArrow',3)
    current('approach-source',x=43,y=12)
    keys('C','RightArrow')
    select_world(lambda row: row['Command'].startswith('TouchTorch|') and '|11384|' in row['Command'])
    for n in range(5):
        s=observe('emitting-'+str(n))
        if any(c['creator']=='11384' and c['x']==44 and c['y']==12 and c['Density']>40 for c in s['gas']): break
        keys('Period')
    else: raise RuntimeError('Mire has not produced the expected visible thick cloud')
    keys('C','RightArrow')
    rows=call('world-actions','thick-cloud-world')
    print(rows,flush=True)
    assert any(r['DisabledCode']=='cloud-too-thick' and r['IsDisabled'] for r in rows['rows']),rows
    capture('01-dense-cloud')
    select_world(lambda row: row['DisabledCode']=='cloud-too-thick')
    newer=observe('thick-click-refused')
    assert newer['tick']==s['tick'] and newer['gas']==s['gas'] and newer['hp']==s['hp'],newer
    if newer['mode']!='Normal': keys('Escape')
    r=current('ready-after-refusal',mode='Normal')
    take_save('Thick',r,'start-brine-receipt')
    return r

if __name__=='__main__': emit()
