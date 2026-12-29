from pathlib import Path
import json
import subprocess
import sys
import time
ROOT=Path(__file__).resolve().parent

def call(name, receipt=None):
    result=subprocess.run([sys.executable, str(ROOT/'native.py'),str(ROOT/f'{name}.cs')], check=True, text=True, capture_output=True)
    raw=result.stdout.strip()
    if receipt:
        (ROOT/f'{receipt}.json').write_text(raw+'\n')
    return json.loads(raw)['data']['result']

def keys(*values):
    subprocess.run([sys.executable,str(ROOT/'key.py'),*values], check=True, capture_output=True, text=True)
    time.sleep(.25)

def await_ready(predicate, attempts=24):
    for _ in range(attempts):
        try:
            state=call('runtime-ready')
        except subprocess.CalledProcessError:
            time.sleep(.3)
            continue
        if predicate(state):
            return state
        time.sleep(.3)
    raise RuntimeError('GameBootstrap readiness timed out')

def start(branch):
    result=call(branch, branch+'-receipt')
    await_ready(lambda s:s['playing'] and s['hasFix'])
    call('focus')
    call('setup')
    time.sleep(.5)
    keys('C')
    await_ready(lambda s:s['player'] is not None)
    return result

def expect(name, **fields):
    value=call('gas-state',name)
    for key, expected in fields.items():
        assert value[key]==expected,(name,key,value[key],expected)
    print(name,{k:value[k] for k in ('zone','x','y','tick','hp','mode','gas','pad')},flush=True)
    return value
