from play_helpers import *
import shutil

def fork_archive(label,suffix):
    s=call('runtime-ready')
    if s['playing']:
        if not s['owned']: raise RuntimeError('Another session is active')
        wait_for_keys();call('stop')
        await_ready(lambda v:not v['playing'] and v['root'] is None,45)
    checkpoint=json.loads((ROOT/'archives'/label/'receipt.json').read_text())['archive']
    lines=(ROOT/'fork-local.cs').read_text().splitlines()
    lines[1]='const string checkpoint = '+json.dumps(checkpoint)+';'
    (ROOT/'fork-archive.cs').write_text('\n'.join(lines)+'\n')
    call('fork-archive','fork-receipt');shutil.copyfile(ROOT/'fork-receipt.json',ROOT/f'{suffix}-fork.json')
    await_ready(lambda v:v['playing'] and v['owned'],55)
    for action in ('focus','input-playtest','setup','enable-owned-keyboard'):call(action)
    if not call('boot-state')['boot'] and not call('runtime-ready').get('player'):
        call('recover-bootstrap',f'{suffix}-recovered-title');assert call('boot-state')['boot']
    try:
        keys('C')
    except RuntimeError:
        time.sleep(.8);keys('C')
    try:
        await_ready(lambda v:v.get('zone')=='Overworld.11.10.0' and v.get('player')=='2699',12)
    except RuntimeError:
        s=call('runtime-ready')
        if not s['player'] and not call('boot-state')['boot']:
            call('recover-bootstrap',f'{suffix}-delayed-bootstrap')
        if call('boot-state')['boot']:
            keys('C')
        await_ready(lambda v:v.get('zone')=='Overworld.11.10.0' and v.get('player')=='2699',24)
