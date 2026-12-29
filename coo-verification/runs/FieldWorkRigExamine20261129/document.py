from pathlib import Path
import json
import shutil
import xml.etree.ElementTree as ET

run = Path(__file__).parent
out = Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/FieldWorkRigExamine20261129')
def read(name):
    return json.loads((run / (name + '.json')).read_text())
def native(name):
    return read(name)['data']['result']
def suite(name):
    root = ET.parse(run.parent.parent / 'results' / (name + '.xml')).getroot()
    totals = {key: int(root.attrib[key]) for key in ('total', 'passed', 'failed')}
    return {**totals, 'failedCases': [case.attrib['name'] for case in root.iter('test-case')
                                    if case.attrib['result'] != 'Passed']}
verified = {}
for status, label in [('repaired','Repaired'),('damaged','Delivered')]:
    initial = native(f'{status}-continued')
    before, after = (native(f'{status}-{stage}-reading') for stage in ('before','after'))
    assert {key: val for key, val in before.items() if key != 'log'} == {
        key: val for key, val in after.items() if key != 'log'}
    visible = native(f'{status}-overview')
    restored = native(f'{status}-overview-restored')
    details = native(f'{status}-details')
    assert visible['lines'] == restored['lines']
    assert 'Crafting → Forge for batches' in next(s['Text'] for s in details['sections'] if s['Heading'] == 'Use notes')
    menu = native(f'{status}-action-menu')
    verified[status] = {
        'checkpoint': label, 'originalTick': initial['tick'], 'originalPosition': initial['player'],
        'interaction': ['Continue', *(['Up', 'northeast'] if initial['player'] != before['player'] else []),
                        'C', 'southeast', 'X', 'Tab', 'Escape'],
        'relevantActions': [row for row in menu['rows'] if row['Command'].startswith(('CraftKit', 'Repair', 'RigUnavailable'))],
        'overviewPages': visible['count'], 'firstPageLines': visible['lines'],
        'detailsPages': details['count'], 'firstOptionalPage': details['lines'], 'sameOverviewAfterDetails': True,
        'stateMatchedAfterReading': {key: val for key, val in before.items() if key != 'log'},
    }
preserved = read('guard-after')
prefs = read('preference-restoration')
for name in ('01-ready-overview.png','02-optional-details.png','03-repair-overview.png'):
    shutil.copyfile(run / 'screens' / name, out / name)
(out / 'observations.json').write_text(json.dumps({
    'region': 'Peat Works', 'zone': 'Overworld.17.7.0', 'editor': 'Unity 6000.3.4f1',
    'scenarios': verified,
    'testsBefore': suite('rig-reader-red-20261129'),
    'testsAfter': suite('rig-reader-final-20261129'),
    'preservation': {**preserved, 'preferences': prefs},
}, indent=2, ensure_ascii=False) + '\n')
