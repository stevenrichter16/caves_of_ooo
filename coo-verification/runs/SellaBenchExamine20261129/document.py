from pathlib import Path
import hashlib
import json
import shutil
import xml.etree.ElementTree as ET

run = Path(__file__).parent
out = Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/SellaBenchExamine20261129')
out.mkdir(parents=True, exist_ok=True)
def read(name):
    return json.loads((run / (name + '.json')).read_text())
def native(name):
    return read(name)['data']['result']
def suite(name):
    root = ET.parse(run.parent.parent / 'results' / (name + '.xml')).getroot()
    totals = {key: int(root.attrib[key]) for key in ('total', 'passed', 'failed', 'skipped')}
    failures = {case.attrib['fullname']: case.findtext('./failure/message')
                for case in root.iter('test-case') if case.attrib['result'] == 'Failed'}
    return {**totals, 'failures': failures}
def quote(name):
    return next(row for row in native(name)['rows'] if row['Display'].startswith('prepare dressing'))
def document(name):
    view = native(name)
    return {'title': view['title'], 'tick': view['tick'], 'pages': view['count'],
            'firstPage': view['lines'], 'optionalHeadings': [s['Heading'] for s in view['sections'] if s['DetailsOnly']]}
baseline = suite('dressing-bench-art-base-20261129')
after = suite('dressing-bench-reader-green-20261129')
assert baseline['failures'] == after['failures'] and after['passed'] == 295
unchanged = native('missing-cord-before')
assert unchanged == native('missing-cord-after')
assert native('missing-cord-overview-return')['lines'] == native('missing-cord-overview')['lines']
before = native('damaged-before-reading')
assert before == native('damaged-after-reading')
paid = native('dressing-earned')
assert paid == native('finished-continue')
pins = {str(file.relative_to(run/'archive')): hashlib.sha256(file.read_bytes()).hexdigest()
        for file in sorted((run/'archive').rglob('Quick.*'))}
for name in ('01-missing-cord-overview.png','02-missing-cord-menu.png','03-bracing-requirements.png','04-prepared-in-play.png'):
    shutil.copyfile(run / 'screens' / name, out / name)
(out / 'observations.json').write_text(json.dumps({
    'region': "Sella's dressing shelter", 'zone': 'Overworld.15.7.0', 'editor': 'Unity 6000.3.4f1',
    'missingCordBeforeChange': {'state': native('baseline-state'), 'action': quote('baseline-menu'),
                                'reader': document('baseline-overview')},
    'missingCordAfterChange': {'stateMatchedThroughReadAndAttempt': unchanged, 'action': quote('missing-cord-menu'),
                               'reader': document('missing-cord-overview'), 'details': document('missing-cord-details')},
    'ordinaryBraceAndPreparation': {
        'beforeApproach': native('earned-supplies-arrival'), 'approachKeys': read('earned-approach'),
        'stateThroughBrokenRead': before, 'reader': document('damaged-overview'),
        'afterBrace': native('repaired-in-play'), 'availableAction': quote('stocked-ready-menu'),
        'paidAndMatchedAfterFreshContinue': paid, 'savePins': pins,
    },
    'regression': {'readerBefore': suite('dressing-bench-reader-red-valid-20261129'),
                   'targetedAfter': after, 'matchedOldArtCheck': baseline, 'oldMain': '8dfd7af9a'},
    'preservation': {**read('guard-after'), 'preferences': read('preference-restoration')},
}, indent=2, ensure_ascii=False)+'\n')
