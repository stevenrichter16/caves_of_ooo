from pathlib import Path
from xml.etree import ElementTree as ET
import hashlib
import json
import shutil

run=Path(__file__).resolve().parent
repo=Path('/Users/steven/caves-of-ooo')
dest=repo/'Docs/Verification/MachineSystems/ExactBuyerLanding20261129'
def load(file):
    return json.loads(file.read_text())
def value(name):
    return load(run/(name+'.json'))['data']['result']
def sha(file):
    return hashlib.sha256(file.read_bytes()).hexdigest()
def test(name):
    source=run/name
    result=ET.parse(source).getroot()
    return {**{key:result.get(key) for key in ('total','passed','failed','skipped','duration')},
            'nonpassing':[case.get('name') for case in result.iter('test-case') if case.get('result')!='Passed'],
            'xmlSha256':sha(source)}
def archive(name):
    record=load(run/'archives'/name/'receipt.json')
    assert all(sha(Path(record['archive'])/file)==digest for file,digest in record['files'].items())
    return {key:record[key] for key in ('archive','game','files')}

before=value('landing-occupied')
fresh=value('occupied-after-continue')
paid=value('seller-paid-once')
arrived=value(sorted(p.stem for p in run.glob('return-with-exact-load-*.json'))[-1])
assert before['OrderID']==fresh['OrderID']==paid['OrderID']==arrived['OrderID']
assert before['Escrow']==fresh['Escrow']==16 and before['Payout']==fresh['Payout']==0
assert paid['drams']==fresh['drams']+16 and paid['holder']==fresh['buyer'] and paid['Payout']==0
assert arrived['phase']=='Delivered' and arrived['holder']==fresh['buyer']
assert arrived['contained']==paid['contained']==fresh['contained']
assert (arrived['bx'],arrived['by'])==(arrived['HomeX'],arrived['HomeY'])

preserved=load(run/'guard-after.json')
prefs=load(run/'preference-restoration.json')
assert all(not state['changed'] for state in preserved.values()) and all(v['matched'] for v in prefs.values())
red=test('red.xml')
final=test('final-owned.xml')
assert red['passed']=='9' and red['failed']=='2' and final['passed']=='257' and final['failed']=='0'

fields=('tick','x','y','hp','buyer','bx','by','buyerHP','phase','Budget','Escrow','Payout','drams','HasPickupStance',
        'PickupX','PickupY','OrderID','Note','box','holder','contained','stock','well','wellReady','publicPhase','publicBox','cargo')
names=('legacy-loaded','legacy-cancelled','exact-booked','landing-occupied','occupied-after-continue',
       'still-waiting-at-the-same-spot','traveler-steps-aside','seller-paid-once')
selected={name:{key:entry[key] for key in fields} for name in names if (entry:=value(name))}
selected['at-exact-pickup']={key:value('walk-to-exact-loading-'+next(
  p.stem.rsplit('-',1)[-1] for p in sorted(run.glob('walk-to-exact-loading-*.json'))
  if load(p)['data']['result']['phase']=='Carrying'))[key] for key in fields}
selected['delivered']={key:arrived[key] for key in fields}
captures=['01-exact-booking-quote.png','02-loading-spot-occupied.png','03-payment-after-exact-pickup.png']
archives={'blocked':archive('Blocked'),'delivered':archive('Delivered')}
if (run/'archives/Repaired/receipt.json').is_file():
    for name in ('delivered-cargo-continued','traveler-receives-both-measures','well-restored-with-the-purchased-clay'):
        selected[name]={key:entry[key] for key in (*fields,'inventory') if key in (entry:=value(name))}
    archives['repaired']=archive('Repaired')
    captures.append('04-well-uses-the-paid-clay.png')
dest.mkdir(parents=True,exist_ok=True)
screens={}
for name in captures:
    shutil.copyfile(run/'screens'/name,dest/name)
    screens[name]=sha(dest/name)
quote=value('new-quote-menu')
receipt={
 'setup':{'seed':65,'zone':'Overworld.11.10.0','hardware':'Apple M5','unity':'6000.3.4f1',
          'source':'GleanersPaidBuyer20261129/Booked','worldControlsDuringThisTrial':[]},
 'quote':next(row for row in quote['rows'] if row['Command'].startswith('GleanersClayBook:')),
 'observations':selected,'alternateReachabilityObserved':value('reachable-other-square'),
 'blockedReader':value('blocked-marker-examine'),'saveArchives':archives,'checks':{'baseline':red,'final':final},
 'screenshots':screens,'guardedFiles':preserved,'preferences':prefs}
(dest/'observations.json').write_text(json.dumps(receipt,indent=2)+'\n')
