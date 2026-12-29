from pathlib import Path
import time
from helper_run import SOURCE, SOURCE_FILES, enter_game, stop, snap
from play_helpers import ROOT, keys, call

def state(label):
    return call('watch-state', label)

def menu():
    keys('C', 'B')
    result = call('world-actions')
    if result['picker']:
        index = next(i for i, row in enumerate(result['rows']) if row['Command'] == 'PickTarget:2697')
        keys(*(['DownArrow'] * (index - result['cursor']) + ['Enter']))
        result = call('world-actions')
    assert result['open'] and result['target'] == '2697', result
    return result

def begin_watch(result):
    index = next(i for i, row in enumerate(result['rows']) if row['Command'] == 'WatchPorter')
    keys(*(['DownArrow'] * (index - result['cursor']) + ['Enter']))

def main():
    call('final-environment', 'environment-before')
    enter_game(SOURCE, SOURCE_FILES, 'retail')
    base = state('00-start')
    assert base['tick'] == 1060 and (base['wx'], base['wy']) == (27, 20), base
    assert not base['dev'] and not base['watching'] and not base['reveal'], base
    assert not any(row['Command'] == 'WatchPorter' for row in menu()['rows'])
    keys('Escape', 'Period')
    comparison = state('01-retail-wait')
    assert comparison['tick'] == 1070 and (comparison['wx'], comparison['wy']) == (27, 19), comparison
    stop('retail')
    enter_game(SOURCE, SOURCE_FILES, 'developer')
    call('dev-on')
    result = menu()
    assert any(row['Command'] == 'WatchPorter' for row in result['rows']), result
    begin_watch(result)
    start = state('02-paused')
    assert start['tick'] == 1060 and start['watching'] == '2697' and not start['playing'], start
    assert start['focus'] and start['reveal'] and (start['fx'], start['fy']) == (27, 20), start
    snap('01-paused-at-pickup')
    time.sleep(2.15)
    assert state('03-paused-stable')['tick'] == start['tick']
    # Direction keys cannot move the player while the camera is detached.
    keys('RightArrow')
    assert state('04-movement-suppressed')['tick'] == start['tick']
    keys('Period')
    step = state('05-stepped')
    for field in ['tick', 'zone', 'px', 'py', 'hp', 'wx', 'wy', 'phase', 'OrderID', 'held', 'escrow']:
        assert step[field] == comparison[field], (field, step[field], comparison[field])
    assert (step['fx'], step['fy']) == (27, 19)
    keys('Space')
    begin = time.monotonic()
    first = state('06-auto-start')
    assert first['playing'] and first['tick'] >= step['tick'], first
    hidden = None
    for i in range(55):
        time.sleep(.2)
        row = state(f'auto-{i:02}')
        assert (row['px'], row['py']) == (base['px'], base['py']), row
        if not row['visible'] and row['watching'] == '2697':
            hidden = row
            break
    assert hidden is not None and hidden['reveal'] and hidden['focus'], hidden
    assert (hidden['fx'], hidden['fy']) == (hidden['wx'], hidden['wy']), hidden
    keys('Space')
    pause = state('07-auto-paused')
    assert not pause['playing'] and pause['watching'] == '2697', pause
    assert pause['tick'] > first['tick'] and time.monotonic() - begin >= 4, pause
    snap('02-following-outside-player-sight')
    time.sleep(2.15)
    assert state('08-auto-pause-stable')['tick'] == pause['tick']
    keys('Escape')
    exit_state = state('09-returned')
    assert exit_state['tick'] == pause['tick'] and not exit_state['focus'] and not exit_state['watching'] and not exit_state['reveal'], exit_state
    assert exit_state['explored'] == pause['explored'] and exit_state['visible'] == pause['visible'], exit_state
    snap('03-return-to-player')
    keys('F5')
    time.sleep(.55)
    return pause['tick']

if __name__ == '__main__':
    try:
        print('Native porter watch passed through pause, step, automatic playback and exit at tick', main(), flush=True)
    finally:
        stop('cleanup')
        call('final-environment', 'environment-after')
