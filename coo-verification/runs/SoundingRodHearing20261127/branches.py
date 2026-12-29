from depths import *
from ore_reader import inventory_search, close_inventory

def snapshot_paths():
    root=Path(json.loads((ROOT/'scenario-begin.json').read_text())['data']['result']['root'])
    valid=[f for f in root.glob('*/Quick.json') if (f.parent/'Quick.sav.gz').stat().st_size>0]
    assert len(valid)==1,valid
    receipt={'data':{'result':{'target':str(valid[0].parent)}}}
    (ROOT/'scenario-quick-receipt.json').write_text(json.dumps(receipt)+'\n')
    return valid[0]

def restart(label):
    call('stop',label+'-cleanup-before')
    await_ready(lambda s:not s['playing'] and not s['compiling'])
    start_checkpoint(label)
    call('input-playtest')

def hunter(s, identity):
    return next((h for h in s['hunters'] if h['ID']==identity),None)

def eligible(s):
    return [h for h in s['hunters'] if 3<=h['distance']<=h['radius'] and h['hp']>0 and not h['target'] and h['energy']>=885 and h['goals'] and h['goals'][-1].get('acted') is True and s['tick']-s['noise']>max(h['window'],1)]

def first_save(label,s):
    f=snapshot_paths()
    if not (f.parent/'Quick.json.bak').exists():
        keys('F5')
        time.sleep(.5)
    return take_save(label,s,'scenario-quick-receipt')

def assert_common(a,b,ident):
    assert all(a[k]==b[k] for k in ('zone','x','y','tick','hp','player','noise','rod','last','notebook','reach','refusal')),(a,b)
    assert hunter(a,ident)==hunter(b,ident),(hunter(a,ident),hunter(b,ident))

def compare():
    common=hear('common-before-menus')
    candidates=eligible(common)
    assert len(candidates)>0 and common['rod'] and common['refusal'] is None,candidates
    ident=candidates[0]['ID']
    (ROOT/'comparison-target.txt').write_text(ident+'\n')
    inventory_search('sounding')
    keys('F1')
    detail=call('reader-full','f1-survey-reach')
    copy=' '.join(s['Text'] for s in detail['sections'])
    assert detail['blueprint']=='SoundingRod' and 'can draw nearby creatures that hunt by sound' in copy,copy
    capture('01-rod-f1')
    close_inventory()
    preview=hear('before-fork')
    assert_common(common,preview,ident)
    first_save('Common',preview)

    restart('Common')
    quiet0=hear('quiet-before')
    assert_common(preview,quiet0,ident)
    keys('Period')
    quiet=hear('quiet-wait')
    assert quiet['noise']==quiet0['noise'] and quiet['notebook']==quiet0['notebook']
    assert quiet['tick']==quiet0['tick']+10,quiet
    target=hunter(quiet,ident)
    assert target is not None and target['target']!=quiet['player'],target
    capture('02-quiet-wait')
    take_save('QuietWait',quiet)

    restart('Common')
    before=hear('strike-before')
    assert_common(preview,before,ident)
    keys('C','Period')
    menu=call('world-actions','rod-world-menu')
    option=next(row for row in menu['rows'] if row['Command']=='SoundGround')
    assert f"survey up to {before['reach']} paces" in option['Display'],option
    capture('03-survey-action')
    select_world(lambda row: row['Command']=='SoundGround')
    loud=hear('rod-strike')
    assert loud['noise']==before['tick'] and loud['last']==before['tick'] and len(loud['notebook'])==len(quiet['notebook'])+1,loud
    assert loud['tick']==quiet['tick'] and loud['x']==quiet['x'] and loud['y']==quiet['y'],loud
    h=hunter(loud,ident)
    print('target change',target,h,flush=True)
    assert h is not None and h['target']==loud['player'] and any(g['type']=='KillGoal' and g['target']==loud['player'] for g in h['goals']),h
    capture('04-rod-pursuit')
    take_save('RodStrike',loud)

    restart('RodStrike')
    fresh=hear('strike-fresh')
    assert_common(loud,fresh,ident)
    inventory_search('sounding')
    keys('Enter')
    select_item('Command=ReadSurveyLog')
    capture('05-survey-notebook')
    close_inventory()
    logged=hear('notebook-read-free')
    assert_common(fresh,logged,ident)
    call('stop','final-play-cleanup')
    await_ready(lambda s:not s['playing'] and not s['compiling'])
    print(call('final-environment','final-editor'),flush=True)
if __name__=='__main__': compare()
