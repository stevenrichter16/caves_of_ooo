"""Native input and private save forks adapted from the accepted Dry Hem validation."""
import hashlib
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import time

from play_helpers import ROOT, await_ready, call, keys

def native_fork(source, expected, label):
    for name, pin in expected.items():
        assert hashlib.sha256((source / name).read_bytes()).hexdigest() == pin, name
    code = (ROOT / 'fork-template.cs').read_text().replace('CHECKPOINT_PATH', json.dumps(str(source)))
    with tempfile.NamedTemporaryFile(mode='w', dir=ROOT, suffix='.cs') as script:
        script.write(code)
        script.flush()
        proc = subprocess.run([sys.executable, str(ROOT / 'native.py'), script.name],
                              text=True, capture_output=True, timeout=45)
        if proc.returncode: raise RuntimeError((proc.stdout, proc.stderr[-2500:]))
    raw = json.loads(proc.stdout)
    (ROOT / f'{label}-fork.json').write_text(json.dumps(raw, indent=2) + '\n')

def enter_game(source, expected, zone, label):
    print('Opening private Continue', label, flush=True)
    native_fork(source, expected, label)
    await_ready(lambda s: s['playing'] and s['owned'] and not s['compiling'], 30)
    call('focus')
    call('setup')
    call('input-playtest')
    for attempt in range(10):
        ready = call('runtime-ready')
        title = call('boot-state', f'{label}-title')
        if ready['owned'] and ready['zone'] == zone and not title['boot'] and not title['picker']:
            return
        if title['boot']:
            try:
                keys('C')
            except RuntimeError as error:
                print('Continue key attempt', str(error)[-500:], flush=True)
        time.sleep(.3)
    raise RuntimeError(('Native Continue did not reach the expected zone', ready, title))


def stop(label):
    state = call('runtime-ready')
    if not state['owned']:
        return
    call('stop', f'{label}-stop')
    await_ready(lambda s: not s['playing'] and s['root'] is None, 20)

def snap(label):
    if (ROOT / 'screens' / (label + '.png')).is_file(): return
    screenshot = ROOT / 'screens/current.png'
    screenshot.unlink(missing_ok=True)
    call('capture')
    for _ in range(40):
        if screenshot.is_file() and screenshot.read_bytes().endswith(b'IEND\xaeB`\x82'):
            screenshot.rename(screenshot.with_name(f'{label}.png'))
            return
        time.sleep(.1)
    raise RuntimeError('ScreenCapture did not settle')

def route(label):
    return call('route-state', label)

def choose(row):
    menu = call('world-actions')
    assert menu['open'], menu
    idx = next(i for i, action in enumerate(menu['rows']) if action['display'] == row)
    direction = 'DownArrow' if idx >= menu['cursor'] else 'UpArrow'
    keys(*([direction] * abs(idx - menu['cursor']) + ['Enter']))

def archive(label, receipt, tick):
    source = json.loads((ROOT / receipt).read_text())['data']['result']['target']
    source = Path(source)
    for _ in range(25):
        if json.loads((source / 'Quick.json').read_text())['Turn'] == tick:
            break
        time.sleep(.2)
    else:
        raise RuntimeError('Expected quicksave did not settle')
    data = subprocess.run([sys.executable, str(ROOT / 'archive.py'), label, receipt],
                          text=True, check=True, capture_output=True, timeout=20)
    return json.loads(data.stdout)

