from pathlib import Path
import json
import subprocess
import sys
import time
ROOT=Path(__file__).resolve().parent

def call(name, receipt=None):
    reads={'current','footing-state','runtime-ready','pace-state','key-job','world-actions','final-environment','boot-state','supply-state','pack-cursor'}
    for _ in range(3 if name in reads else 1):
        result=subprocess.run([sys.executable,str(ROOT/'native.py'),str(ROOT/f'{name}.cs')],text=True,capture_output=True)
        if result.returncode==0:
            raw=result.stdout.strip()
            if receipt:
                (ROOT/f'{receipt}.json').write_text(raw+'\n')
            return json.loads(raw)['data']['result']
        time.sleep(.2)
    raise RuntimeError((name,result.stdout[-850:],result.stderr[-850:]))

def wait_for_keys():
    for _ in range(18):
        if not call('key-job'):
            return
        time.sleep(.3)
    raise RuntimeError('Key sequence still pending')

def press_keys(*values):
    for attempt in range(2):
        result = subprocess.run([sys.executable, str(ROOT/'key.py'), *values], text=True, capture_output=True)
        if result.returncode == 0:
            return
        if attempt == 0 and 'key sequence is already pending' in result.stdout:
            wait_for_keys()
            continue
        raise RuntimeError((values, result.stdout, result.stderr))

def keys(*values):
    press_keys(*values)
    time.sleep((len(values)-1)*.21+.35)
    wait_for_keys()

def await_ready(predicate, attempts=24):
    previous = None
    for _ in range(attempts):
        try:
            state=call('runtime-ready')
        except RuntimeError as error:
            previous = str(error)[:500]
            time.sleep(.5)
            continue
        if predicate(state):
            return state
        if state != previous:
            print("Waiting for isolated Editor", state, flush=True)
            previous = state
        time.sleep(.5)
    raise RuntimeError(('GameBootstrap readiness timed out', previous))
