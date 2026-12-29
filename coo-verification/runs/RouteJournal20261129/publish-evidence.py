import hashlib
import json
from pathlib import Path
import shutil
import xml.etree.ElementTree as E
run = Path(__file__).resolve().parent
repo = Path('/Users/steven/caves-of-ooo')
proof = repo/'Docs/Verification/MachineSystems/RouteJournal20261129'
read = lambda name: json.loads((run/(name+'.json')).read_text())['data']['result']
cases = ['01-earned-harvest','02-recording','04-waypoint','06-crossing','07-fresh-draft','08-west-bank',
         '09-saved','10-fresh-saved','11-saved-reader','prompt-start','prompt-cancelled','prompt-saved']
before, after = read('environment-before'), read('environment-after')
assert before == after and after['saveRoot'] is None and not after['playing'], (before, after)
guards = json.loads((run/'guard-after.json').read_text())
assert not any(group['changed'] for group in guards.values()), guards
naming_buttons = [read('prompt-click-'+name) for name in ('cancel','save')]
assert [value['button'] for value in naming_buttons] == ['Cancel','Save']
files = ['01-crossing-and-required-stop.png','02-name-and-save-a-route.png','03-named-route-after-continue.png']
for image in files:
    shutil.copy2(run/'screens'/image, proof/image)
hashes = {name: hashlib.sha256((proof/name).read_bytes()).hexdigest() for name in files}
archive_names = ['DraftAtCrossing', 'NamedWestBankRoute']
pins = {name: json.loads((run/'archives'/name/'receipt.json').read_text())['files'] for name in archive_names}
def test_counts(name):
    parsed = E.parse(run/name).getroot()
    return {key: int(parsed.get(key)) for key in ('total','passed','failed','skipped')}
data = {'checks': {name: test_counts(name+'.xml') for name in ('red','final')}, 'saveArchives': pins,
        'normalSaveAndTrackedFileGuards': guards, 'editorRestored': after, 'screenshots': hashes,
        'readerButtons': naming_buttons, 'world': {name: read(name) for name in cases}}
(proof/'observations.json').write_text(json.dumps(data, indent=2)+'\n')
