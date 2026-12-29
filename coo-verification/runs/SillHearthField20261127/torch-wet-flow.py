from earned_flow import *

TORCH='5af19e50c1904d1bae18f0978a67e61a'
FIRE='25611'
SPELL='Hydromancy_ConjureWater'


def observed(label):
    s=call('torch-state',label)
    print(label,{k:s[k] for k in ('zone','x','y','tick','hp','sp','drams')},s['objects'],flush=True)
    return s


def exact(s, identity=TORCH):
    return next(obj for obj in s['objects'] if obj['ID']==identity)


def take_torch():
    keys('G')
    raw=call('torch-state')
    if exact(raw)['held']==raw['actor']: return
    pickup=call('pickup')
    assert pickup['open'],pickup
    i=next(idx for idx, item in enumerate(pickup['items']) if item['ID']==TORCH)
    if i!=pickup['cursor']:
        batch('DownArrow' if i>pickup['cursor'] else 'UpArrow',abs(i-pickup['cursor']))
    keys('Enter')
    normal()
    s=call('torch-state')
    assert exact(s)['held']==s['actor'],s


def torch_isolate_menu(label, key='Period', command='LightTorch'):
    keys('C',key)
    m=call('world-actions',label)
    if not any(r['Command']==command for r in m['rows']):
        if any(r['Command']=='PickCell' for r in m['rows']) and not any(r['Command'].startswith('PickTarget') for r in m['rows']):
            select_world(lambda r:r['Command']=='PickCell')
            m=call('world-actions',label+'-cell')
        target=next(r for r in m['rows'] if r['Command'].startswith('PickTarget') and TORCH in r['Command'])
        select_world(lambda r:r['Command']==target['Command'])
        m=call('world-actions',label+'-torch')
    assert any(r['Command']==command and not r['IsDisabled'] for r in m['rows']),m
    return m


def drop_torch():
    keys('I')
    if call('action-popup')['panel']==0: keys('Tab')
    if call('action-popup')['query']!='torch': keys('Slash',*list('TORCH'),'Enter')
    keys('Enter')
    menu=call('action-popup')
    assert menu['subject']==TORCH,menu
    select_item('Command=drop |')
    normal()


def fire_menu(label):
    m=aim(FIRE,label)
    assert any(r['Command']=='DryGear|'+TORCH and not r['IsDisabled'] for r in m['rows']),m
    return m


def learn(name):
    s=call('torch-skills')
    assert s['selected']==name,s
    keys('Enter')
    q=call('torch-skills','torch-learn-'+name)
    assert q['PendingPurchase']==name and q['PendingCost']==1,q
    keys('RightArrow','Enter')
    s=call('torch-skills','torch-earned-'+name)
    assert s['points']==q['points']-1 and 'Learned' in s['Notice'],s
    return s


def get_wet():
    try:
        fork('TorchPublicFireStart')
        if not (ROOT/'archives/TorchTrialStarted').exists():
            take('TorchTrialStarted','last-fork')
        base=observed('dry-torch-start')
        assert (base['tick'],base['x'],base['y'],base['sp'],base['hp'])==(7300,39,11,2,42)
        assert exact(base)['light'] and exact(base)['wet']==0 and exact(base)['held']==base['actor']
        assert exact(base,FIRE)['light'] and exact(base,FIRE)['temperature']>400
        keys('X')
        m=call('torch-skills','torch-skills-opening')
        hydro=next(d for d in m['disciplines'] if d['Class']=='HydromancySkill')
        if hydro['index']!=m['DisciplineIndex']:
            batch('E' if hydro['index']>m['DisciplineIndex'] else 'Q',abs(hydro['index']-m['DisciplineIndex']))
        learned=learn('HydromancySkill')
        hydro=next(d for d in learned['disciplines'] if d['Class']=='HydromancySkill')
        r=next(row for row in hydro['rows'] if row['Class']==SPELL)
        if r['idx']!=learned['SkillIndex']:
            batch('DownArrow' if r['idx']>learned['SkillIndex'] else 'UpArrow',abs(r['idx']-learned['SkillIndex']))
        m=learn(SPELL)
        if m['AssignedSlot']<0:
            assert m['CanAssign'] and m['slots'][2]['name'] is None,m
            keys('I','RightArrow','RightArrow','Enter')
            m=call('torch-skills','torch-conjure-water-slot')
        assert m['AssignedSlot']==2 and m['slots'][2]['command']=='CommandConjureWater',m
        keys('X')
        take('TorchLearnedWater','last-fork')
        keys('LeftArrow','LeftArrow')
        current('torch-drop-cell',x=37,y=11)
        drop_torch()
        s=observed('dry-torch-on-ground')
        assert (exact(s)['x'],exact(s)['y'])==(37,11)
        if exact(s)['light']:
            torch_isolate_menu('torch-normal-extinguish',command='ExtinguishTorch')
            select_world(lambda r:r['Command']=='ExtinguishTorch')
            normal()
        s=observed('dry-torch-out-on-ground')
        assert exact(s)['wet']==0 and exact(s)['light']==False
        keys('LeftArrow','LeftArrow')
        current('torch-cast-cell',x=35,y=11)
        for step in range(4):
            m=call('torch-skills')
            if m['hotbar']==2: break
            keys('RightBracket')
        assert call('torch-skills')['hotbar']==2
        keys('Enter')
        m=call('current','torch-cast-direction-menu')
        assert m['mode']!='Normal',m
        keys('RightArrow')
        s=observed('torch-wetted-by-cast')
        assert exact(s)['wet']>0.35 and exact(s)['light']==False
        snap('drying-01-wet-loose-torch')
        take('TorchWetGround','last-fork')
        keys('RightArrow','RightArrow')
        current('torch-wet-pickup-cell',x=37,y=11)
        take_torch()
        s=observed('torch-wet-acquired')
        take('TorchWetAcquired','last-fork')
        walk(35,10,'torch-wet-return-to-fire')
        # A torch can be lit while held or lying beside the actor. Demonstrate the wet refusal on the floor.
        drop_torch()
        s=observed('torch-wet-beside-public-fire')
        assert exact(s)['wet']>0.35
        torch_isolate_menu('torch-wet-refusal-menu')
        select_world(lambda r:r['Command']=='LightTorch')
        stopped=observed('torch-wet-light-refused')
        assert s['tick']==stopped['tick'] and not exact(stopped)['light'] and exact(stopped)['wet']==exact(s)['wet']
        assert any('too wet to light' in l.lower() for l in stopped['log']),stopped
        snap('drying-02-wet-refusal')
        normal()
        take_torch()
        s=observed('torch-wet-packed-at-fire')
        assert exact(s)['held']==s['actor'] and exact(s)['wet']>0.35,s
        take('TorchWetBesideFire','last-fork')
    finally:
        if call('runtime-ready')['owned']:
            leave('torch-wetting-finish')

if __name__=='__main__': get_wet()
