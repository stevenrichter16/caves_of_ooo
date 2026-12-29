from play_helpers import *
from caravan_helpers import choose,keep,back_out
from importlib.machinery import SourceFileLoader
snap=SourceFileLoader('media',str(ROOT/'caravan-media.py')).load_module().snap
label=sys.argv[1]

def measured(phase):
    v=call('locker-state',label+'-'+phase)
    print(phase,{k:v[k] for k in ('x','y','lx','ly','tick','hp','weight','grip','penalty','acidResistance')},flush=True)
    return v

def open_menu(phase):
    back_out()
    for _ in range(3):
        keys('C')
        if call('current')['mode']=='AwaitingTalkDirection': break
    else: raise RuntimeError('Could not enter ordinary direction picker')
    keys('UpArrow')
    view=call('world-actions',label+'-'+phase+'-menu')
    if any(row['Command']=='PickTarget:13286' for row in view['rows']):
        choose(view,'PickTarget:13286')
        view=call('world-actions',label+'-'+phase+'-locker-menu')
    assert view['mode']=='WorldActionMenuOpen',view
    return view

def read(phase,weight):
    v=open_menu(phase)
    choose(v,'Examine')
    r=call('reader-full',label+'-'+phase+'-reader')
    assert r['blueprint']=='SoddenWorksLocker',r
    text=' '.join(section['Text'] for section in r['sections'])
    if label=='old':
        assert 'Haul weight:' not in text,r
    else:
        assert f'Haul weight: {weight} lb' in text,r
        snap('0'+str({'loaded':1,'lighter':2,'moved':3}[phase])+'-'+phase)
    back_out()

def wear_apron():
    keys('I','Tab')
    p=call('pack-cursor','new-pack-before-equip')
    assert p['panel']==1,p
    items=[i for i,r in enumerate(p['rows']) if r['id'] is not None]
    idx=next(i for i in items if p['rows'][i]['id']=='15134')
    delta=items.index(idx)-items.index(p['cursor'])
    if delta:
        keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
    keys('Enter')
    v=call('pack-cursor','new-apron-actions')
    pos=next(i for i,r in enumerate(v['actions']) if r['command']=='equip_auto')
    delta=pos-v['popupCursor']
    if delta:
        keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
    keys('Enter')
    back_out()
    state=measured('apron-worn')
    assert state['acidResistance']==50 and any(i['ID']=='15134' and i['equippedBy']==state['actor'] for i in state['worn']),state

if __name__=='__main__':
    start=measured('start')
    assert (start['x'],start['y'],start['lx'],start['ly'],start['weight'])==(63,7,61,6,76),start
    keys('Numpad1','Numpad7')
    at=measured('beside')
    assert (at['x'],at['y'])==(61,7),at
    read('loaded',76)

    v=open_menu('open-for-apron')
    choose(v,'OpenContainer')
    c=call('pickup-state',label+'-loot-before')
    assert c['open'] and c['container']=='13286',c
    index=next(i for i,r in enumerate(c['items']) if r['ID']=='15134' and r['BlueprintName']=='AcidworkerApron')
    d=index-c['cursor']
    if d: keys(*(['DownArrow' if d>0 else 'UpArrow']*abs(d)))
    keys('Enter')
    back_out()
    light=measured('apron-taken')
    assert light['weight']==64 and any(row['ID']=='15134' and row['carriedBy']==light['actor'] for row in light['carried']),light
    assert {row['ID'] for row in light['items']}=={row['ID'] for row in at['items']}-{'15134'},light
    read('lighter',64)
    menu=open_menu('grip')
    choose(menu,'HaulObject')
    held=measured('in-hand')
    assert held['grip']=='13286',held
    keys('DownArrow')
    moved=measured('moved-in-hand')
    assert (moved['x'],moved['y'],moved['lx'],moved['ly'],moved['weight'])==(61,8,61,7,64),moved
    release=open_menu('release')
    choose(release,'ReleaseHaul')
    final=measured('released')
    assert final['items']==light['items'] and final['grip'] is None and final['speed']==light['speed'],final
    read('moved',64)
    if label=='new': wear_apron()
    keep(label.capitalize()+'LockerPulled')
