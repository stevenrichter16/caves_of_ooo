from pathlib import Path
import gzip
import hashlib
import json
import shutil
import xml.etree.ElementTree as ET

run = Path(__file__).parent
proof = Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/PorterShallowFooting20261129')

def data(file):
    return json.loads((run/f'{file}.json').read_text())['data']['result']

def report(file):
    raw = (run/f'{file}.xml').read_bytes()
    root = ET.fromstring(raw)
    return raw, {
        'counts': {key: int(root.get(key)) for key in ('passed', 'failed', 'skipped')},
        'failures': {case.get('name'): case.findtext('failure/message')
                     for case in root.iter('test-case') if case.get('result') == 'Failed'}
    }

reports = {name: report(name) for name in ('red','final','combined-control','crossing-candidate','crossing-control')}
assert set(reports['red'][1]['failures']) == {
    'PlainSurfaceWaterKeepsTheOnlyReceivingStepOpen(6,False)',
    'PlainSurfaceWaterKeepsTheOnlyReceivingStepOpen(5,True)'}
assert reports['crossing-candidate'][1]['counts'] == reports['crossing-control'][1]['counts'] == {'passed': 3, 'failed': 0, 'skipped': 0}
assert set(reports['final'][1]['failures']) | set(reports['red'][1]['failures']) | {'MountedOutletPreviewsItsEffectsOnPickupAccessAndIntakeBiteCoverage'} == set(reports['combined-control'][1]['failures'])
for name, failure in reports['final'][1]['failures'].items():
    assert reports['combined-control'][1]['failures'][name] == failure
for name, (raw, result) in reports.items():
    (proof/f'{name}.xml.gz').write_bytes(gzip.compress(raw, mtime=0))

pre, wet, dry, fresh, final = (data(key) for key in (
    'candidate-dry', 'candidate-after-native-action', 'dry-after-native-action', 'candidate-fresh-continue', 'candidate-receipt'))
assert pre['tick'] == 1060 and pre['porter'] == [27, 20] and pre['water'] == 0
assert wet['tick'] == dry['tick'] == fresh['tick'] == 1070 and wet['porter'] == dry['porter'] == fresh['porter'] == [27,19]
assert wet['water'] == fresh['water'] > 0 and dry['water'] == 0
assert all(state['phase'] == 'Carrying' and state['holder'] == '2697' for state in (pre,wet,dry,fresh))
assert final['phase'] == 'Delivered' and final['holder'] == '2695' and final['delivered'] and final['water'] == 0
for field in ('worker','workerHp','wetWorker','order','fare','box','shelf','cargo'):
    assert all(state[field] == pre[field] for state in (wet,dry,fresh,final)), field
guard = json.loads((run/'guard-after.json').read_text())
assert all(not group['changed'] for group in guard.values())
screens = list((run/'screens').glob('*-0[1-3]-*.png'))
assert len(screens) == 4, screens
for shot in screens:
    shutil.copyfile(shot, proof/shot.name)
record = {
    'setup': {'earnedCheckpoint': 'GleanersOneMeasure20261127/Carrying1060', 'controlledAbility': [data(f'{branch}-controlled-skill') for branch in ('dry','candidate')]},
    'before': pre, 'nativeDryWait': dry, 'nativeJetBlast': wet, 'freshContinue': fresh, 'delivered': final,
    'normalPreservation': guard, 'tests': {name: val[1] for name,val in reports.items()},
    'screenshots': {shot.name: hashlib.sha256(shot.read_bytes()).hexdigest() for shot in screens},
}
(proof/'observations.json').write_text(json.dumps(record, indent=2) + '\n')
print({'final': reports['final'][1]['counts'], 'unchangedControl': reports['combined-control'][1]['counts'],
       'tickAtShelf': final['tick'], 'originalBox': final['box'], 'shelf': final['holder'],
       'controlSurface': dry['water'], 'wetSurface': wet['water'], 'preserved': guard})
