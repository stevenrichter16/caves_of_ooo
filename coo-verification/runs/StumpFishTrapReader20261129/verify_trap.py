from caravan_helpers import back_out
from caravan_media import snap
from play_helpers import *
from start import start
from wild import stop
from work import aims, work

TRAP='71547'
ZONE='Overworld.2.5.0'

def read(section,result):
    return next(s for s in result['sections'] if s['Heading']==section)

def carry_examine():
    keys('I')
    for _ in range(7):
        view=call('pack-cursor')
        if view['panel']==1:
            break
        keys('Tab')
    assert view['panel']==1,view
    item_rows=[n for n,e in enumerate(view['rows']) if e['id']]
    index=next(n for n in item_rows if view['rows'][n]['id']==TRAP)
    delta=item_rows.index(index)-item_rows.index(view['cursor'])
    if delta:
        keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
    keys('Enter')
    popup=call('pack-cursor','carried-item-menu')
    assert popup['rows'][popup['cursor']]['id']==TRAP, popup
    assert all(row['command']!='TakeTrapFish' for row in popup['actions']),popup
    idx=next(n for n,r in enumerate(popup['actions']) if r['command']=='Examine')
    delta=idx-popup['popupCursor']
    if delta:
        keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
    keys('Enter')

def verify(label):
    start('fork-'+label,label+'-fork',ZONE)
    before=call('state',label+'-before')
    assert before['position']==[44,12] and before['trap']['ID']==TRAP,before
    assert not any(i['BlueprintName']=='LakePerch' for i in before['pack']),before
    if label=='placed':
        assert before['tick']==8450 and before['hp']==38 and before['trap']['position']==[45,12],before
        assert before['trap']['Held']==0 and before['trap']['projected']==1 and before['stock'] is None,before
        menu=aims(work(45,12),TRAP,'TakeTrapFish')
        assert menu['target']==TRAP,menu
        row=next(r for r in menu['rows'] if r['Command']=='TakeTrapFish')
        assert not row['IsDisabled'] and row['Display']=='take the fish (1)' and 'as many fish as you can carry' in row['Hint'],row
        assert any(r['Command'].startswith('TakeUp|') for r in menu['rows']),menu
        move=next(r for r in menu['rows'] if r['Command'].startswith('MovePick|'))
        assert 'keeps its catch' in move['Hint'] and 'fuel' not in move['Hint'],move
        keys('DownArrow')
        assert call('world-actions','placed-trap-menu')['selected']=='take the fish (1)'
        snap('03-placed-trap-actions')
        keys('X')
    else:
        assert before['tick']==8460 and before['hp']==20 and before['trap']['carried'],before
        assert before['trap']['position'] is None and before['trap']['Held']==1,before
        assert before['stock']['Available']==6 and before['stock']['Capacity']==7,before
        carry_examine()

    overview=call('read-ui',label+'-overview')
    assert overview['open'] and overview['subject']==TRAP and overview['count']==1,overview
    visible=' '.join(overview['lines'])
    for required in ('up to one fish every half day','Holds up to 4 fish','Take the fish'):
        assert required in visible,(required,overview)
    for deferred in ('same stock','one fish per day','A wicker weir','pack up camp'):
        assert deferred not in visible,(deferred,overview)
    if label=='placed':
        current=read('Current state',overview)['Text']
        assert 'Holds 1 fish' in current and 'Dusk' in current,current
        assert 'Right now you can: take the fish (1)' in visible and 'hand it over' not in read('How to use',overview)['Text'],overview
        snap('01-placed-trap')
    else:
        assert 'It holds 1 fish. Set the trap down to collect them.' in visible,overview
        assert 'Choose Set down from your pack' in visible and 'cascade basin' in visible,overview
        assert 'The next fish' not in visible and 'Can be set down on open ground' not in visible,overview
        snap('02-carried-trap')

    keys('Tab')
    detail=call('read-ui',label+'-details')
    notes=read('Use notes',detail)
    assert notes['DetailsOnly'] and read('Description',detail)['DetailsOnly'],detail
    assert all(s in notes['Text'] for s in ('same stock','one fish per day','Taking it up keeps the catch')),detail
    if label=='placed':
        for _ in range(detail['count']):
            if 'one fish per day' in ' '.join(detail['lines']):
                snap('04-trap-details')
                break
            keys('RightArrow')
            detail=call('read-ui')
        else:
            raise AssertionError(detail)
    keys('Escape')
    assert call('read-ui',label+'-overview-restored')==overview
    back_out()
    assert call('state',label+'-after')==before,before
    print(label,before['tick'],before['trap'],before['stock'],flush=True)

if __name__=='__main__':
    for label in sys.argv[1:] or ('placed','carried'):
        try:
            verify(label)
        finally:
            stop()
