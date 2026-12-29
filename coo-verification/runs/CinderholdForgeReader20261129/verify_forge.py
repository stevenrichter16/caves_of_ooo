from caravan_helpers import back_out
from caravan_media import snap
from play_helpers import *
from start import start
from wild import stop
from work import aims, work

FORGE='25612'
ZONE='Overworld.6.6.0'
CHOICES=(
    'Forge a weapon with a blade, a haft and a binding.',
    'Re-forge a weapon made from parts with one replacement part.',
    'Temper a melee weapon with one quench brew that has an effect.',
)

def read(section, result):
    return next(s for s in result['sections'] if s['Heading']==section)

def verify():
    start('fork-forge','forge-fork',ZONE)
    before=call('state','forge-before')
    assert before['location']==[56,6] and before['tick']==7510 and before['hp']==42,before
    assert any(i['ID']=='28404' and i['units']==2 for i in before['pack']),before
    original=work(55,5,'forge-world-action')
    menu=aims(original,FORGE,'CraftKit')
    assert menu['target']==FORGE and any(row['Command']=='CraftKit' for row in menu['rows']),menu
    snap('03-forge-actions')
    keys('X')
    overview=call('read-ui','forge-overview')
    assert overview['open'] and overview['subject']==FORGE and overview['page']==0,overview
    how=read('How to use',overview)
    assert all(line in how['OverviewText'].split('\n') for line in CHOICES),overview
    assert 'Right now you cannot: Craft (Pick a complete set of supplies first' in how['Text'],overview
    visible=' '.join(overview['lines'])
    assert 'choose Craft' in visible and 'cost and limits' in visible.lower(),visible
    for text in ('a blade', 'replacement part', 'quench brew', 'removes any temper', 'choose an action on the item in your pack'):
        assert text in visible, (text,visible)
    assert 'dismantle tool' not in visible and 'A hearth and work surface' not in visible,visible
    snap('01-forge-first-read')

    keys('Tab')
    details=call('read-ui','forge-details')
    recipes=read('Use notes',details)
    assert recipes['DetailsOnly'] and read('Description',details)['DetailsOnly'],details
    for text in ('temper the new weapon', '1 iron spike + 2 fire clay + 2 leather binding → 1 hand pump', 'dismantle tool', 'recovered iron blank'):
        assert text in recipes['Text'],(text,recipes)
    for _ in range(details['count']):
        if 'dismantle tool' in ' '.join(details['lines']) or 'make hand pump' in ' '.join(details['lines']):
            snap('02-forge-recipes-in-details')
            break
        keys('RightArrow')
        details=call('read-ui','forge-visible-recipe-page')
    else:
        raise AssertionError(details)
    keys('Escape')
    restored=call('read-ui','forge-overview-restored')
    assert overview['lines']==restored['lines'],restored
    back_out()
    assert before==call('state','forge-after'),before
    print('Native Continue, forge 25612, three visible recipe choices, Details catalogue, same 7510 tick and inventory.',flush=True)

if __name__=='__main__':
    try:
        verify()
    finally:
        stop()
