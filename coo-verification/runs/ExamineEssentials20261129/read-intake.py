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

def run():
    for _ in range(45):
        ready=call('compiled')
        if ready['ready'] and not ready['compiling'] and not ready['playing'] and ready['privateRoot'] is None: break
        time.sleep(.8)
    else: raise RuntimeError('Reader not compiled or editor busy')
    start('fork-archive','fork-receipt','Overworld.19.7.0')
    before=call('field-state','before')
    keys('C','Y','X')
    ui=call('read-ui','essentials')
    assert ui['open'] and ui['title']=='braced pump intake'
    guide=next(s['Text'] for s in ui['sections'] if s['Heading']=='How to use')
    print('Guide:',guide,flush=True)
    print('Default:',ui['page'],ui['count'],ui['lines'],flush=True)
    assert 'working hand pump' in guide and '20 units' in guide and 'fill' in guide
    assert 'pack up camp' not in guide.lower() and 'hand it over' not in guide.lower()
    flavor=next(s for s in ui['sections'] if s['Heading']=='Description')
    assert flavor['DetailsOnly'] and not any('pegged timber' in l for l in ui['lines'])
    assert '[Tab] Details' in ui['footer'] and ui['tick']==before['tick']
    capture('01-intake-essentials.png')
    keys('Tab')
    details=call('read-ui','details')
    print('Details:',details['lines'],flush=True)
    assert details['count']==1 and 'pegged timber' in ' '.join(details['lines'])
    assert '[Tab] Overview' in details['footer'] and details['tick']==before['tick']
    capture('02-intake-description.png')
    keys('Escape')
    overview=call('read-ui','returned-overview')
    assert overview['lines']==ui['lines'] and overview['tick']==before['tick']
    keys('Escape')
    after=call('field-state','after')
    assert all(v==after[k] for k,v in before.items() if k!='log'),(before,after)
    assert after['log'][-1]=='Examined braced pump intake.',after['log']

if __name__=='__main__':
    try: run()
    finally:
        if call('runtime-ready')['owned']:
            call('stop')
            await_ready(lambda v:not v['playing'] and v['root'] is None,50)
