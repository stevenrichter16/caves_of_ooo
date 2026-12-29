from play_helpers import *

def start(checkpoint='fork-archive',receipt='fork-receipt',zone='Overworld.17.7.0'):
    await_ready(lambda v:not v['playing'] and not v['compiling'] and v['root'] is None,45)
    call(checkpoint,receipt)
    await_ready(lambda v:v['playing'] and v['owned'] and not v['compiling'],55)
    for step in ('focus','input-playtest','setup','enable-owned-keyboard'):
        for attempt in range(4):
            try:
                call(step)
                break
            except RuntimeError as error:
                if '"message":null' not in str(error) or attempt == 3: raise
                time.sleep(.5)
    continued=False
    for attempt in range(12):
        value=call('runtime-ready')
        if continued and value['player'] and value['zone']==zone and not value['compiling'] and not call('boot-state')['boot']: return value
        if value['player'] is None and not call('boot-state')['boot']:
            try:call('recover-bootstrap',receipt+'-boot')
            except RuntimeError:time.sleep(.65)
        if call('boot-state')['boot']:
            try:
                press=call('title-key-tick',receipt+'-continue')
                continued=press['saw']
                print('Continue',press,flush=True)
            except RuntimeError:
                time.sleep(.4)
        time.sleep(.23)
    raise RuntimeError(('native Continue did not open the exact region',zone,value))

if __name__=='__main__':print(start(),flush=True)
