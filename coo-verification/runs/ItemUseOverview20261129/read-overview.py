import shutil
from caravan_helpers import *
from start import start

def capture(target):
    actual=ROOT/'screens/current.png'
    actual.unlink(missing_ok=True)
    call('capture')
    for _ in range(30):
        time.sleep(.12)
        if actual.exists() and actual.stat().st_size>0:
            time.sleep(.15)
            shutil.copyfile(actual,ROOT/'screens'/target)
            return
    raise RuntimeError('No screenshot captured')

def guide_for(view):
    return next(section for section in view['sections'] if section['Heading']=='How to use')

def run():
    for _ in range(48):
        ready=call('compiled')
        if ready['ready'] and not ready['compiling'] and not ready['playing'] and ready['privateRoot'] is None: break
        time.sleep(.8)
    else:
        raise RuntimeError(('Reader not compiled or editor busy',ready))

    start('fork-archive','fork-receipt','Overworld.19.7.0')
    before=call('field-state','before')
    keys('C','Y','X')
    ui=call('read-ui','intake-overview')
    assert ui['open'] and ui['title']=='braced pump intake', ui
    guide=guide_for(ui)['Text']
    assert all(term in guide for term in ('working hand pump', '20 units', 'Choose Fill','hazardous')), guide
    assert 'pick-up' not in guide and 'pack up camp' not in guide, guide
    assert '[Tab] Details' in ui['footer'] and ui['tick']==before['tick'], ui
    assert '3/5 covered' in ' '.join(ui['lines']), ui
    print('Intake overview', ui['page'],ui['count'],ui['lines'],flush=True)
    capture('01-intake-overview.png')

    keys('Tab')
    details=call('read-ui','intake-details')
    detail=' '.join(details['lines'])
    print('Intake details', details['count'], detail,flush=True)
    assert 'south 6/6' in detail and '[Tab] Overview' in details['footer'], details
    assert details['tick']==before['tick']
    capture('02-intake-details.png')
    keys('Escape')
    overview=call('read-ui','intake-restored-overview')
    assert overview['lines']==ui['lines'] and overview['tick']==before['tick'], overview
    keys('Escape')

    keys('C','B','X')
    guard=call('read-ui','guard-overview')
    print('Guard overview', guard['title'], guard['lines'],flush=True)
    assert guard['title']=='camp guard frame', guard
    assert all(term in guide_for(guard)['Text'] for term in ('camp box','braced pump intake','Assign camp guard frame')), guard
    capture('03-guard-overview.png')
    keys('Escape')

    keys('I')
    view=call('pack-cursor')
    for _ in range(5):
        if view['panel']==1: break
        keys('Tab')
        view=call('pack-cursor')
    assert view['panel']==1, view
    keys('Slash','H','A','N','D','Enter')
    view=call('pack-cursor','pump-selected')
    assert view['rows'][view['cursor']]['id']=='15189',view
    capture('04-hand-pump-pack.png')
    keys('F1')
    pump=call('read-ui','hand-pump-overview')
    assert pump['title']=='hand pump' and 'Choose Fill' in guide_for(pump)['Text'], pump
    assert any(section['Heading']=='Use notes' and not section['DetailsOnly'] for section in pump['sections']), pump
    assert any(section['Heading']=='Description' and not section['DetailsOnly'] for section in pump['sections']), pump
    keys('Escape','Escape')

    after=call('field-state','after')
    assert all(v==after[k] for k,v in before.items() if k!='log'),(before,after)
    print('Matched world at', after['tick'], 'hp', after['hp'],flush=True)

if __name__=='__main__':
    try: run()
    finally:
        if call('runtime-ready')['owned']:
            call('stop')
            await_ready(lambda v:not v['playing'] and v['root'] is None,50)
