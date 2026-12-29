from play_helpers import *
try:
    start = call('final-environment','before')
    assert not start['changing'] and start['saveRoot'] is None and not start['sceneDirty'], start
    call('fork','fork-receipt')
    await_ready(lambda s:s['playing'] and s['owned'] and not s['compiling'],48)
    call('focus')
    call('setup')
    call('input-playtest')
    for _ in range(25):
        state = call('runtime-ready')
        menu = call('boot-state')
        if menu['boot']:
            keys('C')
            break
        if state['zone'] == 'Overworld.2.6.0':
            break
        time.sleep(.25)
    await_ready(lambda s:s['playing'] and s['owned'] and s['zone']=='Overworld.2.6.0',48)
    field = call('survey','field')
    assert field['tick']==560 and field['hp']==40, field
    print({k:v for k,v in field.items() if k!='exits'},flush=True)
    print('Available east exits:', [(r['Y'],len(r['steps'])) for r in field['exits']],flush=True)
except Exception:
    if call('runtime-ready')['owned']:
        call('stop','failure-stop')
    raise
