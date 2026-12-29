from paid import *
from pathlib import Path
import json


def stop():
    if call('runtime-ready')['owned']:
        call('stop')
        await_ready(lambda s:not s['playing'] and s['root'] is None,55)


def keep_new(label,tick):
    back_out()
    keys('F5')
    session=json.loads((ROOT/'fork-receipt.json').read_text())['data']['result']
    metadata=Path(session['root'])/GAME/'Quick.json'
    for _ in range(18):
        if json.loads(metadata.read_text())['Turn']==tick: break
        time.sleep(.24)
    else: raise RuntimeError(f'Could not verify private save at {tick}')
    subprocess.run([sys.executable,str(ROOT/'archive.py'),label,'fork-receipt.json'],check=True,capture_output=True,text=True)


def first():
    start('fork-visitor','fork-receipt',ZONE)
    start_info=observe('original-visitor')
    assert start_info['tick']==3400 and start_info['ready'] and start_info['hp']==29, start_info
    native={o['ID'] for o in start_info['residents'] if o['BlueprintName'] in ('MawToad','SariSnake')}
    assert len(native)==4 and start_info['order'] is None and start_info['box'] is None, start_info
    get_still()
    saved=observe('original-still-with-residents')
    assert {o['ID'] for o in saved['residents'] if o['BlueprintName'] in ('MawToad','SariSnake')}==native,saved
    keep_new('WildOriginalStill',saved['tick'])
    g=call('grid'); taken=False
    for x,y in [(64,7),(64,8),(63,8),(62,8)]:
        if g['rows'][y][x]!='.':continue
        menu=work(x,y,'store-existing-water-menu')
        pred=lambda row: row['Command'].startswith('PourLiquidVessel|water|12|') and row['Command'].endswith(f'|{x}|{y}')
        if not any(pred(row) and not row['IsDisabled'] for row in menu['rows']):
            back_out()
            continue
        choose(menu,pred)
        back_out()
        fresh=observe('water-left-on-the-east-side')
        assert any(o['ID']==FLASK and o['volume']==0 for o in fresh['pack']),fresh
        taken=True
        break
    assert taken,'No visible legal place to leave the clean water beside the shed case'
    walk(53,4,'walk-to-local-mire',minimum_health=18)
    q='FillLiquidVessel|17832|bog-mire'
    choose(aims(work(52,3,'shed-mire-quote'),'17832',q),q)
    back_out()
    s=observe('original-shed-mire-filled')
    assert any(o['ID']==FLASK and o['volume']==12 and o['liquid']=='bog-mire' for o in s['pack']),s
    s=observe('original-still-and-shed-mire')
    assert {o['ID'] for o in s['residents'] if o['BlueprintName'] in ('MawToad','SariSnake')}==native,s
    keep_new('WildStillAndMire',s['tick'])
    snap('01-earned-still-case')
    print('Earned at Peat Works with all four original animals',s['tick'],s['hp'],flush=True)

if __name__=='__main__':
    try: first()
    finally: stop()
