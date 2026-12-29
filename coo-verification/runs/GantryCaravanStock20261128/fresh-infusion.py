from play_helpers import *
try:
    r=call('import-loadout','infusion-fresh-continue')
    original=json.loads((ROOT/'infused-bought-salt.json').read_text())['data']['result']
    assert r==original and r['dagger']=='2703' and r['tier']==2,(r,original)
    print('Fresh Continue matched purchased mineral work',r,flush=True)
finally:
    call('stop','infusion-fresh-stop')
    await_ready(lambda s:not s['playing'] and s['root'] is None,45)
