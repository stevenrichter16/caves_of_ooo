import sys
from wild import *

STILL_ID='17835'

def present_state(label):
    return call('paid-state',label)

def pack_examine():
    keys('I')
    for _ in range(7):
        view = call('pack-cursor')
        if view['panel']==1: break
        keys('Tab')
    assert view['panel']==1,view
    indices=[n for n,e in enumerate(view['rows']) if e['id']]
    index=next(i for i in indices if view['rows'][i]['id']==STILL_ID)
    delta=indices.index(index)-indices.index(view['cursor'])
    keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta))) if delta else None
    keys('Enter')
    popup=call('pack-cursor','carried-original-popup')
    assert popup['rows'][popup['cursor']]['id']==STILL_ID,popup
    choice=next(i for i,r in enumerate(popup['actions']) if r['command']=='Examine')
    delta=choice-popup['popupCursor']
    if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
    keys('Enter')

def exact_menu(x,y,label):
    menu=work(x,y)
    if menu['target']!=STILL_ID:
        menu=aims(menu,STILL_ID,lambda _:False)
    assert menu['target']==STILL_ID,menu
    return call('world-actions',label)

def section(record, heading):
    return next(s for s in record['sections'] if s['Heading']==heading)

def state_same(before,after):
    assert {k:v for k,v in before.items() if k!='log'}=={k:v for k,v in after.items() if k!='log'},(before,after)

def guide(label, expected_tick, place):
    start('fork-'+label,label+'-fork',ZONE)
    before=present_state(label+'-before')
    assert before['tick']==expected_tick and before['hp']==33,before
    flask=next(i for i in before['pack'] if i['ID']==FLASK)
    assert flask['liquid']=='bog-mire' and flask['volume']==4,flask
    if place:
        assert before['still']==[41,3] and before['player']==[41,2],before
        menu=exact_menu(41,3,'placed-original-menu')
        blockers=[r for r in menu['rows'] if r['IsDisabled'] and 'settle' in r['Display'].lower()]
        assert blockers and any('fire' in r['DisabledReason'].lower() for r in blockers),menu
        keys('X')
    else:
        pack_examine()

    opened=call('read-ui',label+'-overview')
    assert opened['open'] and opened['subject']==STILL_ID and opened['page']==0,opened
    concise=section(opened,'How to use')['OverviewText']
    seen=' '.join(opened['lines'])
    if place:
        assert all(s in seen for s in ('brew the mix','Settle at least 4 mire','Bake 8 mire','Distil 4 brine','separate empty flask')),opened
        assert 'within 2 cells' in seen and 'uses all the mire' in seen and 'leaves any extra mire' in seen,opened
        assert 'full batch' not in seen and 'crust option' not in seen,opened
        assert 'stand beside' in concise.lower(),opened
    else:
        assert all(s in seen for s in ('choose set down','Brew reagents','settle mire','bake fire clay','distil brine')),opened
        assert 'empty flask' not in seen,opened
    snap('02-placed-still' if place else '01-carried-still')

    keys('Tab')
    detail=call('read-ui',label+'-details')
    assert section(detail,'Use notes')['DetailsOnly'] and section(detail,'Description')['DetailsOnly'],detail
    if place:
        notes=section(detail,'Use notes')['Text']
        assert all(s in notes for s in ('5 fuel per flask','Baking fire clay spends 10 fuel','Distilling spends 5 fuel','clear, dry ground','brew a full batch')),detail
        for _ in range(detail['count']):
            if 'Baking fire clay spends 10 fuel' in ' '.join(detail['lines']):
                break
            keys('RightArrow')
            detail=call('read-ui')
        else:
            raise AssertionError(detail)
        snap('03-still-fuel-and-notes')
    keys('Escape')
    restored=call('read-ui',label+'-overview-restored')
    assert restored['lines']==opened['lines'],(opened,restored)
    back_out()
    state_same(before,present_state(label+'-after'))
    print(label, 'exact still',opened['subject'],'pages',opened['count'],'unchanged tick',expected_tick,flush=True)

def hot_check():
    start('fork-heated','heated-fork',ZONE)
    before=present_state('heated-original')
    assert before['tick']==4190 and before['still']==[49,7],before
    menu=exact_menu(49,7,'heated-live-actions')
    options=[r for r in menu['rows'] if r['Command'].startswith('SettleLiquid|water|')]
    assert len(options)==1 and not options[0]['IsDisabled'],menu
    choose(menu,options[0]['Command'],'04-settle-one-earned-flask')
    back_out()
    after=present_state('heated-settled')
    flask=next(i for i in after['pack'] if i['ID']==FLASK)
    assert after['tick']==4200 and flask['volume']==1 and flask['liquid']=='water',after
    print('settled exact flask',FLASK,'4 mire to 1 clean water',after['tick'],flush=True)

if __name__=='__main__':
    stages=sys.argv[1:] or ['carrying','placed','heated']
    for label in stages:
        try:
            if label=='heated': hot_check()
            else: guide(label,4940 if label=='placed' else 4760,label=='placed')
        finally:
            stop()
