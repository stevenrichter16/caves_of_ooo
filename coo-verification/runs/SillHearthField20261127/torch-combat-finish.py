from earned_flow import *
import importlib.util
spec=importlib.util.spec_from_file_location('wet_flow',str(ROOT/'torch-wet-flow.py'))
wet=importlib.util.module_from_spec(spec); spec.loader.exec_module(wet)
try:
    a=call('torch-threats','torch-clear-route'); assert not a['threats'] and a['hp']>0, a
    keys('LeftArrow','LeftArrow')
    current('torch-safe-return-to-fire',x=35,y=11)
    wet.drop_torch()
    s=wet.observed('torch-wet-beside-public-fire')
    assert wet.exact(s)['wet']>0.35 and wet.exact(s,wet.FIRE)['temperature']>=300
    wet.torch_isolate_menu('torch-wet-refusal-menu')
    select_world(lambda r:r['Command']=='LightTorch')
    cold=wet.observed('torch-wet-light-refused')
    assert s['tick']==cold['tick'] and wet.exact(cold)==wet.exact(s)
    assert any('too wet to light' in l.lower() for l in cold['log']),cold
    snap('drying-02-wet-refusal')
    normal()
    wet.take_torch()
    held=wet.observed('torch-wet-packed-at-fire')
    assert wet.exact(held)['held']==held['actor'] and wet.exact(held)['wet']>0.35
    take('TorchWetBesideFire','last-fork')
finally:
    leave('torch-wet-matched-stage-close')
