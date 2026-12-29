from caravan_helpers import *
from start import start
import re
import shutil

game='c6079358f8fc4e4d83fd8416612932e3'
zone='Overworld.19.7.0'

def menu(direction, receipt):
    keys('C',direction)
    return call('world-actions',receipt)

def act(view,prefix, suffix='', via=None):
    target=next(i for i,a in enumerate(view['rows']) if a['Command'].startswith(prefix)
             and a['Command'].endswith(suffix) and (via is None or a['via']==via) and not a['IsDisabled'])
    delta=target-view['cursor']
    keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)), 'Enter')
    back_out()

def state(name):
    return call('field-state',name)

def local(snapshot,id):
    return next(x for x in snapshot['local'] if x['ID']==id)

def packed(snapshot,id):
    return next(x for x in snapshot['pack'] if x['ID']==id)

def survey(view):
    return next(line for line in view['status'] if line.startswith('Pickup survey'))

def coverage(view):
    return int(re.search(r'box guard (\d+)/',survey(view)).group(1))

def open_step(view,step):
    return step in survey(view).split('loading approaches ',1)[-1].split(' · ',1)[0].split(', ')

def capture(name):
    p=ROOT/'screens/current.png'
    p.unlink(missing_ok=True)
    call('capture')
    for _ in range(48):
        time.sleep(.18)
        if p.exists() and p.stat().st_size>0:
            time.sleep(.15)
            shutil.copyfile(p,ROOT/'screens'/f'{name}.png')
            return
    print('Capture unavailable',name,flush=True)

def finish():
    if call('runtime-ready')['owned']:
        call('stop')
        await_ready(lambda v:not v['playing'] and v['root'] is None,55)

def archive(label, receipt):
    keys('F5')
    time.sleep(.55)
    subprocess.run([sys.executable,str(ROOT/'archive.py'),label,receipt+'.json',game],check=True)

def wait_editor():
    for _ in range(50):
        readiness=call('compiled')
        if readiness['ready'] and not readiness['compiling'] and not readiness['playing'] and readiness['privateRoot'] is None:
            return
        time.sleep(.75)
    raise RuntimeError(('Pickup survey assembly unavailable',readiness))

def inspect(name):
    keys('X','Tab')
    doc=call('read-ui',name+'-document')
    assert doc['open'] and doc['title']=='braced pump intake',doc
    access=next(section for section in doc['sections'] if section['Heading']=='Pickup access')
    assert access['DetailsOnly'],access
    for _ in range(doc['count']):
        if 'PICKUP ACCESS' in doc['lines']:break
        keys('RightArrow')
        doc=call('read-ui',name+'-page')
    assert 'PICKUP ACCESS' in doc['lines'],doc
    capture(name)
    back_out()
    return access

def live():
    try:
        start('fork-archive','initial-start',zone)
        a=state('native-before')
        assert a['tick']==5700 and (a['x'],a['y'])==(15,21),a
        assert local(a,'15194')['guard']=='15195' and local(a,'18119')['contents'][0]['ID']=='10241'
        assert packed(a,'10242')['volume']==12

        keys('UpArrow','UpArrow')
        landing=state('native-loading')
        assert (landing['x'],landing['y'])==(15,19) and landing['tick']==5720,landing
        before=menu('Y','original-survey')
        print('Before',survey(before),flush=True)
        assert coverage(before)==0 and open_step(before,'west') and open_step(before,'south'),before
        capture('01-box-has-no-assigned-guard')
        act(before,'ReleaseFieldGuard|')
        act(menu('RightArrow','box-assignment-menu'),'AssignFieldGuard|')
        transferred=state('native-box-assigned')
        assert local(transferred,'15194')['guard'] is None and local(transferred,'18119')['guard']=='15195',transferred
        after=menu('Y','guarded-storage-survey')
        print('Separate box',survey(after),flush=True)
        assert coverage(after)>0 and open_step(after,'west'),after
        capture('02-box-guard-assigned')
        back_out()

        pour=menu('LeftArrow','pour-choice')
        act(pour,'PourOneLiquidVessel|','|14|19')
        wet=state('native-wet-entry')
        assert packed(wet,'10242')['volume']==11, wet
        pool=next(x for x in wet['local'] if x['BlueprintName']=='PouredLiquidPool' and (x['x'],x['y'])==(14,19))
        assert pool['volume']==1 and local(wet,'18119')['contents']==local(a,'18119')['contents'],wet
        view=menu('Y','wet-loading-survey')
        print('Wet west',survey(view),flush=True)
        assert not open_step(view,'west') and open_step(view,'south'),view
        assert coverage(view)==coverage(after),view
        capture('03-wet-west-entry')
        access=inspect('04-wet-pickup-details')
        assert 'West: blocked' in access['Text'],access
        archive('WetEntry','initial-start')
    finally:
        finish()

def fresh():
    try:
        start('fork-fresh','fresh-start',zone)
        prior=json.loads((ROOT/'native-wet-entry.json').read_text())['data']['result']
        current=state('continued-wet-entry')
        assert all(current[k]==prior[k] for k in ('tick','hp','xp','pack','x','y')),current
        for ident in ('15194','15195','17257','18119'):
            first,second=local(prior,ident),local(current,ident)
            assert all(first[k]==second[k] for k in first if k not in ('visible','goal')),(first,second)
        view=menu('Y','continued-wet-survey')
        old=json.loads((ROOT/'wet-loading-survey.json').read_text())['data']['result']
        assert survey(view)==survey(old),(view,old)
        back_out()
        fill=menu('LeftArrow','fill-choice')
        print('Fill candidate',[(x['Display'],x['Command']) for x in fill['rows'] if 'fill' in x['Display'].lower()],flush=True)
        act(fill,'FillLiquidVessel|',via='10242')
        restored=state('native-brine-recovered')
        assert packed(restored,'10242')['volume']==12, restored
        assert not any(x['BlueprintName']=='PouredLiquidPool' and (x['x'],x['y'])==(14,19) for x in restored['local']),restored
        assert local(restored,'18119')['contents']==local(current,'18119')['contents'],restored
        recovery=menu('Y','after-recovery-survey')
        print('After brine recovery',survey(recovery),flush=True)
        assert open_step(recovery,'west'), recovery
        capture('05-west-entry-restored')
        back_out()
    finally:
        finish()

if __name__=='__main__':
    wait_editor()
    if sys.argv[1]=='live':live()
    elif sys.argv[1]=='fresh':fresh()
