from importlib.machinery import SourceFileLoader
from pathlib import Path

root=Path(__file__).resolve().parent
trial=SourceFileLoader('peat_trial',str(root/'prove-still.py')).load_module()
from work import *
from start import start

def run():
    start('fork-replanned','route-start',trial.ZONE)
    before=trial.layout('intact-route-from-replanned-save')
    assert before['routeProbe']==28 and before['routeUsesSouthDoor'],before
    walk(53,2,'walk-to-the-existing-crossing')
    choose(aims(work(53,3,'crossing-pump-offer'),'15136',by_prefix('PumpLiquid|15136|54|2|')),
           by_prefix('PumpLiquid|15136|54|2|'))
    back_out()
    p=state('same-layout-after-crossing-draw')
    new=next(o for o in p['objects'] if (o['x'],o['y'],o['liquid'])==(54,2,'bog-mire'))
    assert new['volume']==12 and obj(p,'15135')['volume']==12,p
    after=trial.layout('short-route-from-the-same-layout')
    assert after['plan']==before['plan'] and after['stock']==before['stock'] and after['drams']==before['drams'],after
    assert after['routeProbe']==20 and not after['routeUsesSouthDoor'],after
    keys('DownArrow')
    crossed=trial.layout('player-crossed-the-cleared-step')
    assert (crossed['x'],crossed['y'])==(53,3) and crossed['hp']==after['hp'] and crossed['routeProbe']==20,crossed
    snap('05-cleared-step-with-the-same-draft')
    trial.archive('ShortRoute','route-start')

try:
    run()
finally:
    trial.stop()
