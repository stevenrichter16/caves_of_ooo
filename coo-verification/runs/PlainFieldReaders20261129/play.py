import shutil
from caravan_helpers import *
from start import start


def stop():
    if call('runtime-ready')['owned']:
        call('stop')
        await_ready(lambda value: not value['playing'] and value['root'] is None, 50)


def section(doc, name):
    return next(entry for entry in doc['sections'] if entry['Heading'] == name)


def snap(name):
    current = ROOT / 'screens/current.png'
    current.unlink(missing_ok=True)
    call('capture')
    for _ in range(32):
        time.sleep(.13)
        if current.exists() and current.stat().st_size > 0:
            time.sleep(.1)
            shutil.copyfile(current, ROOT / 'screens' / name)
            return
    raise RuntimeError('Screenshot not captured')


def pick_menu(direction, item_id, label):
    keys('C', direction)
    menu = call('world-actions', label+'-initial')
    if any(r['Command'] == 'PickCell' for r in menu['rows']):
        choose(menu,'PickCell')
        menu = call('world-actions', label+'-picker')
    if any(r['Command'] == 'PickTarget:'+item_id for r in menu['rows']):
        choose(menu,'PickTarget:'+item_id)
        menu = call('world-actions', label+'-target')
    assert menu['target'] == item_id, menu
    return menu


def guard():
    start('fork-archive','guard-fork','Overworld.19.7.0')
    before = call('field-state','guard-before')
    keys('C','Y')
    menu=call('world-actions','guard-menu')
    keys('X')
    overview=call('read-ui','guard-overview')
    summary=section(overview,'Current state')['Text']
    assert overview['open'] and overview['title']=='braced pump intake' and overview['count']==1,overview
    assert 'Guard covers 3 of 5 checked approaches.' in summary and 'Exposed from the east and west.' in summary,overview
    assert any(line in summary for line in menu['status'] if line.startswith('Guard covers')),menu
    assert '/6' not in summary and '[Tab] Details' in overview['footer'],overview
    snap('01-intake-overview.png')
    keys('Tab')
    detail=call('read-ui','guard-details')
    assert 'east 0/6' in section(detail,'Guard coverage')['Text'],detail
    assert 'south 6/6' in section(detail,'Guard coverage')['Text'],detail
    snap('02-intake-details.png')
    keys('Escape')
    assert call('read-ui')['lines']==overview['lines']
    back_out()
    after=call('field-state','guard-after')
    assert all(after[k]==v for k,v in before.items() if k!='log'),(before,after)
    print('Intake guard coverage overview, Details and return at tick',after['tick'],flush=True)


def sled():
    start('fork-hauling','sled-fork','Overworld.10.11.0')
    before=call('sled-state','sled-before')
    assert before['tick']==55 and before['grip']=='2142' and before['speed']==81,before
    menu=pick_menu('DownArrow','2143','hauling-sled')
    assert not any(r['Command'].startswith('TakeCargoSled|') for r in menu['rows']),menu
    keys('X')
    reader=call('read-ui','hauling-sled-overview')
    overview=section(reader,'How to use')['Text']
    assert reader['title']=='cargo sled' and 'Let go' in overview and 'Everything here' in overview and 'Recover cargo sled' in overview,reader
    assert 'adds 6 lb' in overview.lower() and 'halves hauling slowdown' in overview,reader
    assert section(reader,'Description')['DetailsOnly'],reader
    snap('03-sled-while-hauling.png')
    back_out()
    assert call('sled-state','sled-after-reading')==before
    menu=pick_menu('DownArrow','2142','let-go')
    verb=next(r for r in menu['rows'] if r['Display'].strip().lower()=='let go')
    choose(menu,verb['Command'])
    back_out()
    released=call('sled-state','sled-released')
    assert released['tick']==55 and released['grip'] is None and released['sled']=='ground' and released['speed']==100,released
    menu=pick_menu('DownArrow','2143','recover-sled')
    verb=next(r for r in menu['rows'] if r['Command'].startswith('TakeCargoSled|2143|'))
    choose(menu,verb['Command'])
    back_out()
    done=call('sled-state','sled-recovered')
    assert done['tick']==65 and done['sled']=='pack' and done['linked'] is None and done['weight']==90,done
    assert (done['loadX'],done['loadY'])==(before['loadX'],before['loadY']),done
    keys('F5')
    print('Let go retained ground sled. Recover returned original sled at tick',done['tick'],flush=True)


if __name__=='__main__':
    tests={'guard':guard,'sled':sled}
    selected=sys.argv[1:] or list(tests)
    for run in selected:
        try:
            tests[run]()
        finally:
            stop()
