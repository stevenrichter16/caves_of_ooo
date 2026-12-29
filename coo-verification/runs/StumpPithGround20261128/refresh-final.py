from play_helpers import *
old = json.loads((ROOT/'before-final-module.json').read_text())['data']['result']
if call('module-ready') == old:
    try:
        call('refresh-project','final-refresh-request')
    except RuntimeError as e:
        print('Refresh returned during reload',str(e)[:165],flush=True)
    for _ in range(65):
        try:
            fresh=call('module-ready')
            if fresh and fresh!=old:
                print('Current reader assembly',fresh,flush=True)
                break
        except RuntimeError:
            pass
        time.sleep(.45)
    else:
        raise RuntimeError('Did not load updated CavesOfOoo assembly')
assert call('has-stump-clue')
