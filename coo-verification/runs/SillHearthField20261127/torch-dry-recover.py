from earned_flow import *
import importlib.util

spec=importlib.util.spec_from_file_location('wet_flow',str(ROOT/'torch-wet-flow.py'))
wet=importlib.util.module_from_spec(spec)
spec.loader.exec_module(wet)


def compare():
    fork('TorchWetBesideFire')
    try:
        start=wet.observed('torch-wait-before')
        assert wet.exact(start)['wet']>0.35 and wet.exact(start)['held']==start['actor']
        keys('Period','Period')
        waited=wet.observed('torch-two-waits-control')
        assert waited['tick']==start['tick']+20 and wet.exact(waited)['wet']>0.35,waited
        assert wet.exact(waited)['fuel']==wet.exact(start)['fuel'] and not wet.exact(waited)['light']
    finally:
        leave('torch-wait-control-finish')


def recover():
    fork('TorchWetBesideFire')
    try:
        s=wet.observed('torch-drying-start')
        baseline=call('torch-state','torch-drying-start-exact')
        for attempt in range(3):
            before=wet.exact(s)['wet']
            if before<=0.35: break
            m=wet.fire_menu(f'torch-drying-quote-{attempt+1}')
            row=next(r for r in m['rows'] if r['Command']=='DryGear|'+wet.TORCH)
            expected=max(0,before-0.25)
            assert f'({round(100*before)}% to {round(100*expected)}%)' in row['Display'],row
            pos=next(i for i,r in enumerate(m['rows']) if r['Display']==m['selected'])
            target=m['rows'].index(row)
            if pos!=target: batch('DownArrow' if target>pos else 'UpArrow',abs(target-pos))
            snap(f'drying-{3+attempt:02d}-torch-preview')
            select_world(lambda r:r['Command']==row['Command'])
            actual=wet.observed(f'torch-drying-result-{attempt+1}')
            assert actual['tick']==s['tick']+10 and wet.exact(actual)['held']==s['actor'],actual
            assert abs(wet.exact(actual)['wet']-expected)<=0.011,actual
            assert wet.exact(actual)['fuel']==wet.exact(baseline)['fuel'] and not wet.exact(actual)['light']
            s=actual
        assert wet.exact(s)['wet']<=0.35
        take('TorchDryBeforeLight','last-fork')
        wet.drop_torch()
        wet.torch_isolate_menu('torch-light-restored-choice')
        select_world(lambda r:r['Command']=='LightTorch')
        normal()
        lit=wet.observed('torch-relit-after-drying')
        assert wet.exact(lit)['light'] and wet.exact(lit)['wet']<=0.35 and wet.exact(lit)['fuel']>0,lit
        assert (wet.exact(lit)['x'],wet.exact(lit)['y'])==(lit['x'],lit['y'])
        snap('drying-05-same-torch-relit')
        take('TorchRelitAfterDrying','last-fork')
    finally:
        leave('torch-recovery-finish')
    fork('TorchRelitAfterDrying')
    try:
        fresh=wet.observed('torch-relit-fresh-continue')
        assert all(fresh[k]==lit[k] for k in ('zone','x','y','tick','hp','sp','drams')),fresh
        assert wet.exact(fresh)==wet.exact(lit),fresh
    finally:
        leave('torch-fresh-finish')

compare()
recover()
