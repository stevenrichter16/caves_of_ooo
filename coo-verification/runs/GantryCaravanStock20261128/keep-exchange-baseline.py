from play_helpers import *
view=call('trade-view')
assert view['trade'] and view['vendor']['id']=='15262' and not any(x['bp']=='PaleSalt' for x in view['stock']),view
try:
    for _ in range(3):
        mode=call('current')['mode']
        if mode=='Normal': break
        keys('Escape')
    assert call('current')['mode']=='Normal'
    keys('F5')
    subprocess.run([sys.executable,str(ROOT/'archive.py'),'Exchange2150','fork-receipt.json'],check=True,capture_output=True)
    receipt=ROOT/'archives/Exchange2150/receipt.json'
    archive=Path(json.loads(receipt.read_text())['archive'])
    assert json.loads((archive/'Quick.json').read_text())['Turn']==2150
    print('Ordinary Gantry exchange baseline saved at 2150',archive,flush=True)
finally:
    call('stop','exchange-baseline-stop')
    await_ready(lambda s:not s['playing'] and s['root'] is None,45)
