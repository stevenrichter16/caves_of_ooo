from play_helpers import *

def choose(view, command):
    rows = view['rows']
    target = next(i for i, row in enumerate(rows) if row['Command'] == command and not row['IsDisabled'])
    cursor = next(i for i, row in enumerate(rows) if row['Display'] == view['selected'])
    if target != cursor:
        keys(*(['DownArrow' if target > cursor else 'UpArrow'] * abs(target - cursor)))
    keys('Enter')

def back_out():
    for _ in range(6):
        if call('current')['mode'] == 'Normal':
            return
        try:
            keys('Escape')
        except RuntimeError as error:
            if '"message":null' not in str(error):
                raise
            time.sleep(.35)
    raise RuntimeError('Could not close the normal UI')

def keep(name):
    assert call('current')['mode'] == 'Normal'
    keys('F5')
    subprocess.run([sys.executable, str(ROOT / 'archive.py'), name, 'fork-receipt.json'],
                   check=True, capture_output=True)
