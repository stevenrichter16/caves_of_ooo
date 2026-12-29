from play_helpers import *
if not call('has-brace-guide'):
    try:
        call('refresh-project','final-refresh-request')
    except RuntimeError as e:
        print('Refresh reload',str(e)[:170],flush=True)
    for _ in range(65):
        try:
            if call('has-brace-guide'): break
        except RuntimeError:
            pass
        time.sleep(.45)
    else: raise RuntimeError('Editor assembly lacks the new equipment wording')
print('New brace wording loaded',flush=True)
