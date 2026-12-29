import hashlib
import json
import xml.etree.ElementTree as ET
from pathlib import Path

run = Path(__file__).resolve().parent
repo = Path('/Users/steven/caves-of-ooo')
target = repo/'Docs/Verification/MachineSystems/WayfarerMiddayShade20261128/observations.json'

def read(name):
    response = json.loads((run/name).read_text())
    return response.get('data', {}).get('result', response)

def sha(file):
    return hashlib.sha256(file.read_bytes()).hexdigest()

phases = (
    'baseline-wayfarer-2930', 'isolated-awning-fixture', 'placement-approach',
    'awning-inventory-commands', 'baseline-installed-awning',
    'before-final-awning-2930', 'final-supplied-awning', 'approach-before-setting-down',
    'new-awning-merchant-arrival', 'next-turn-both-under-awning', 'wayfarer-under-awning-reader',
    'wayfarer-under-awning-dialogue', 'wayfarer-under-awning-trade', 'quiet-under-awning-before-save',
    'fresh-continue-under-awning', 'after-awning-take-up', 'taken-up-exact-awning',
)
source = read('wayfarer-source-pin.json')
assert all(sha(Path(source['source'])/name)==digest for name,digest in source['sha256'].items())
archives = {item.parent.name: read(item.relative_to(run)) for item in sorted((run/'archives').glob('*/receipt.json'))}
assert len(archives)==3
assert all(sha(Path(record['archive'])/name)==digest
           for record in archives.values() for name,digest in record['files'].items())
fields = ('result','total','passed','failed','skipped','inconclusive')
test_summary = {name: {k: ET.parse(run/(name+'.xml')).getroot().attrib[k] for k in fields}
                for name in ('compiled-red','green','final')}
assert test_summary['compiled-red']['failed']=='10'
assert test_summary['final']['total']==test_summary['final']['passed']=='141'
native = {name: read(name+'.json') for name in phases}
expected_stock=[('42019','HealingTonic',1),('42020','DriedMeat',2),('42022','Codex06',1)]
assert [(i['id'],i['bp'],i['qty']) for i in native['wayfarer-under-awning-trade']['stock']]==expected_stock
for name in ('baseline-wayfarer-2930','before-final-awning-2930'):
    assert native[name]['tick']==2930 and native[name]['player']['hp']==38
persistence=read('guard-after.json')
assert persistence=={'quick':{'count':880,'changed':[]},'tracked':{'count':87,'changed':[]}}
report = {'fixture':source, 'run': str(run), 'native':native, 'archives':archives,
          'testSummary':test_summary,'editorAfter':read('final-editor.json'),
          'filePreservation':persistence}
target.write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n')
