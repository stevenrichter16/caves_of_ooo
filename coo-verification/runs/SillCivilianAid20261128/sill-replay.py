from play_helpers import *
from caravan_helpers import choose, keep, back_out, moves
from importlib.machinery import SourceFileLoader
from pathlib import Path
import hashlib
snap=SourceFileLoader('media',str(ROOT/'caravan-media.py')).load_module().snap
patient_id, medicine_id = '10070', '2706'

def patient(s):
    return next(e for e in s['targets'] if e['id'] == patient_id)

def stats(label):
    s=call('sill-state',label)
    p=patient(s)
    print(label,{**{k:s[k] for k in ('x','y','hp','tick','tonics')},'patient':p,'pursuers':[(e['id'],e['x'],e['y']) for e in s['targets'] if e['target']==patient_id]},flush=True)
    return s

def menu(s,label):
    p=patient(s)
    contact=(p['x']-s['x'],p['y']-s['y'])
    assert contact in moves and p['visible'],(p,s)
    keys('C',moves[contact])
    m=call('world-actions')
    while not any(row['Command']=='Chat' for row in m['rows']):
        key='PickTarget:'+patient_id
        choose(m,key if any(row['Command']==key for row in m['rows']) else 'PickCell')
        m=call('world-actions')
    return call('world-actions',label)

def dose(s,units):
    assert s['tonics'] == [{'id':medicine_id,'units':units}],s
    assert len([e for e in s['targets'] if e['aid']])==1,s

def fork_saved(label):
    base=json.loads((ROOT/'source-pin.json').read_text())
    manifest=json.loads((ROOT/'archives'/label/'receipt.json').read_text())
    for name,digest in manifest['files'].items():
        assert hashlib.sha256((Path(manifest['archive'])/name).read_bytes()).hexdigest()==digest
    assert manifest['game']==Path(base['checkpoint']).name
    name='fork-'+label
    (ROOT/(name+'.cs')).write_text((ROOT/'fork-wayfarer.cs').read_text().replace(base['checkpoint'],manifest['archive']))
    subprocess.run([sys.executable,str(ROOT/'start-private.py'),name],check=True)

def stop(label):
    call('stop',label+'-stop')
    await_ready(lambda s:not s['playing'] and s['root']==None,50)

def show_wound(s, label):
    m=menu(s,label+'-menu')
    choose(m,'Examine')
    reader=call('reader-full',label+'-reader')
    assert any('Looks wounded.' in l for l in reader['lines']),reader
    snap(label)
    back_out()

phase=sys.argv[1]
if phase=='danger':
    if call('current')['tick']==2220: keys('Numpad7')
    s=stats('urgent')
    dose(s,2)
    p=patient(s)
    assert 0<p['hp']<p['maxHp'] and p['target'] is None and any(e['target']==patient_id and any(g['active'] for g in e['goals']) for e in s['targets']),s
    m=menu(s,'urgent-menu')
    assert not any(row['Command'].startswith('TreatPatient|') for row in m['rows']),m
    snap('urgent-menu')
    back_out()
    show_wound(s,'urgent-wound')
    after=stats('urgent-unchanged')
    dose(after,2)
    assert after['tick']==s['tick'] and patient(after)['hp']==p['hp'],after
    stop('urgent')
elif phase=='care':
    fork_saved('SillCalmEarnedBaseline')
    s=stats('calm-ready')
    dose(s,2)
    assert patient(s)['hp']==13 and not any(e['target']==patient_id for e in s['targets']),s
    show_wound(s,'calm-wound')
    m=menu(s,'calm-offer')
    command='TreatPatient|'+medicine_id
    assert any(row['Command']==command and 'healing tonic' in row['Display'] and '(1)' in row['Display'] for row in m['rows']),m
    snap('calm-offer')
    choose(m,command)
    after=stats('paid')
    dose(after,1)
    assert patient(after)['hp']==20 and after['hp']==s['hp']==40 and after['tick']==s['tick']+10,after
    log=call('current','paid-log')
    assert any('heals 7 HP.' in line for line in log['log']),log
    snap('care-complete')
    keep('SillTreatedFinal')
    stop('paid')
elif phase=='continue':
    fork_saved('SillTreatedFinal')
    s=stats('fresh-continue')
    dose(s,1)
    assert patient(s)['hp']==20 and not any(e['target']==patient_id for e in s['targets']),s
    m=menu(s,'fresh-full-health-menu')
    assert not any(row['Command'].startswith('TreatPatient|') for row in m['rows']),m
    snap('fresh-full-health')
    back_out()
    restored=stats('fresh-unchanged')
    assert restored['tick']==s['tick'],restored
    dose(restored,1)
    stop('fresh')
