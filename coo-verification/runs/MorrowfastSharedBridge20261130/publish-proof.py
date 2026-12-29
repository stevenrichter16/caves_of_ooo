from copy import deepcopy
from hashlib import sha256
from pathlib import Path
from shutil import copy2
from xml.etree import ElementTree as ET
import json

work = Path(__file__).resolve().parent
repo = Path('/Users/steven/caves-of-ooo')
proof = repo/'Docs/Verification/MachineSystems/MorrowfastSharedBridge20261130'
earlier = work/'packaged-equipment-5ye4moxa'
later = work/'packaged-equipment-dfqjmjw8'
replay = work/'packaged-equipment-h7n34bfx'
build = work.parent.parent/'builds/mac-morrowfast-shared-bridge-20261130'
game = '50e670c30b6d48feb82756df64bd1cbc'

def digest(path):
    return sha256(path.read_bytes()).hexdigest()

def load(path):
    return json.loads(path.read_text())

def state_sha(label):
    return digest(work/label/game/'Quick.sav.gz')

def test_report(name):
    file = work/name
    root = ET.parse(file).getroot()
    return {'path':str(file), 'sha256':digest(file), **{
        attr:int(root.get(attr)) for attr in ('total','passed','failed','skipped')}}

observations = {row['label']:row for row in load(work/'trade-graph.json')}
fixture = load(work/'fixture-note.json')
bulb = fixture['bulb']
mira = observations['matched-start']['worker']
loaded_fish = observations['fish-at-midspan']
loaded_bulbs = [row for row in observations.values() if row['label'].startswith('bulb-deck-')
                and row['workerAt'] == '(24, 14)' and row['pending'] == bulb]
assert len(loaded_bulbs)==1, loaded_bulbs
loaded_bulb = loaded_bulbs[0]
assert loaded_fish['workerAt'] == '(24, 14)' and loaded_fish['phase'] == 'Carrying'
assert loaded_fish['fish'] == [{'ID':'71588','owner':mira,'actualOwner':mira,'count':1}]
assert loaded_bulb['bulbs'] == [{'ID':bulb,'owner':mira,'actualOwner':mira,'count':1}]
assert [observations[x]['workerAt'] for x in ('fish-on-deck-west','fish-at-midspan','fish-on-deck-east')] == ['(23, 14)','(24, 14)','(25, 14)']
loaded_backward = sorted((row for row in observations.values()
                          if row['label'].startswith('bulb-deck-') and row['pending'] == bulb
                          and row['workerAt'] in ('(23, 14)','(24, 14)','(25, 14)')), key=lambda row:row['tick'])
assert [row['workerAt'] for row in loaded_backward] == ['(25, 14)','(24, 14)','(23, 14)']
assert loaded_fish['north'] == loaded_bulb['north'] == [fixture['northLaneBlocker']]
assert observations['west-placed']['boxAt'] == '(21, 15)'
booked = observations['fish-booked']
assert booked['Escrow'] == 7 and booked['Fare'] == 6 and booked['Price'] == 1
assert (booked['LandingX'], booked['LandingY']) == (21,14)
assert observations['fish-deck-c']['fish'][0]['owner'] == '71590'
assert 'clear loading spot' in observations['fish-deck-c']['Note']
assert observations['fish-receipt-window']['Payout'] == 1
assert observations['fish-receipt-window']['food'][0]['owner'] == booked['buyer']
assert observations['fish-receipt-window']['workerPurse']-observations['matched-start']['workerPurse'] == 6
assert observations['matched-start']['buyerPurse']-observations['both-paid']['buyerPurse'] == 7
assert observations['bulb-receipt-check']['received'] == bulb and observations['bulb-receipt-check']['Budget'] == 0
assert observations['bulb-receipt-check']['purse'] == 23
assert observations['both-paid']['purse'] == 24 and observations['both-paid']['Payout'] == 0
for a,b in [('fish-deck-c','fish-loaded-continued'),('fish-progress','fish-carry-continued'),
            ('bulb-booked','bulb-carry-continued'),('both-paid','both-paid-continued')]:
    def fields(key):
        return {field:value for field,value in observations[key].items() if field!='label'}
    assert fields(a)==fields(b),(a,b)
assert state_sha('fish-settlement-approach') == state_sha('settlement-resume')
preservation = [load(run/'preservation.json') for run in (earlier,later,replay)]
for data in preservation:
    assert data['normalSaveFiles']==866 and all(data[k] for k in ('originalFixtureExact','applicationsExact','playerStopped'))
    assert all(value['plistBytesRestored'] for value in data['normalPreferences'].values())
before, after = test_report('red-placement.xml'), test_report('verified.xml')
assert before['failed']==1 and after['passed']==119 and after['failed']==0

images = {
    '01-west-bank-marker': earlier/'west-bank-ground.png',
    '02-place-camp-box': earlier/'west-box-choice.png',
    '03-sella-quote': earlier/'west-box-quote.png',
    '04-pell-quote': later/'pells-east-offer.png',
    '05-paid-continue': later/'finished-no-second-payment.png',
}
for name,file in images.items():
    copy2(file,proof/f'{name}.png')

ordered_labels = ['matched-start','west-placed','stocked','fish-booked','fish-deck-c','fish-loaded-continued',
                  'clear-east','fish-on-deck-west','fish-at-midspan','fish-on-deck-east','fish-progress',
                  'fish-carry-continued','fish-settlement-approach','settlement-resume','fish-receipt-window',
                  'bulb-booked','bulb-carry-continued',*(r['label'] for r in loaded_backward), 'bulb-receipt-check',
                  'both-paid','both-paid-continued']
names = {'fish-deck-c':'fish-blocked','fish-loaded-continued':'fish-blocked-continued'}
state_rows = []
for label in ordered_labels:
    evidence = deepcopy(observations[label])
    evidence['label'] = names.get(label,label)
    evidence['quickSaveSha256'] = state_sha(label)
    state_rows.append(evidence)
document = {'build':load(build/'build-report.json'), 'fixture':fixture, 'preservation':preservation,
            'sourceReview':'Passed. Reciprocal buyer check was tightened after the independent source review.',
            'recordedPlayReview':'Passed.', 'tests':{'before':before,'final':after},
            'observations':state_rows, 'sameMidspan':{'perchTick':loaded_fish['tick'],'bulbTick':loaded_bulb['tick'],
                                                      'position':'(24, 14)'},
            'screenshots':{f'{name}.png':digest(file) for name,file in images.items()},
            'nativeEvidence':[str(path) for path in (earlier,later,replay)]}
(proof/'observations.json').write_text(json.dumps(document,ensure_ascii=False,indent=2)+'\n')
print(document['sameMidspan'])
