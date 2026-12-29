from pathlib import Path
import hashlib,json,sys
import xml.etree.ElementTree as et

run=Path(__file__).resolve().parent
doc=Path(sys.argv[1]).resolve()
read=lambda n:json.loads((run/(n+'.json')).read_text())['data']['result']
after=read('committed-throw')
load=read('fresh-continue')
fields=('zone','x','y','tick','hp','tonic','form','pool','film','area')
assert {k:after[k] for k in fields}=={k:load[k] for k in fields}
assert after['tick']==6880 and after['tonic'] is None and after['hp']==42
assert len(after['film'])==9 and all(x['RemainingRounds']==5 and x['units']==1 for x in after['film'])
pins=json.loads((run/'archive-pins.json').read_text())
for n,sha in pins['files'].items():
    assert hashlib.sha256((Path(pins['archive'])/n).read_bytes()).hexdigest()==sha
test=et.parse(run.parent.parent/'results'/'brine-tonic-field-20261129.xml').getroot()
assert test.get('failed')=='0' and int(test.get('passed'))>0
data={'start':read('before-stand-off'),'dryStandOff':read('dry-stand-off'),'preview':read('exact-aim'),
      'after':after,'freshContinue':load,'savedGameplayFieldsMatch':True,
      'nativeTests':{k:int(test.get(k)) for k in ('total','passed','failed','skipped','inconclusive')},
      'earnedSave':pins,'outcomeSave':json.loads((run/'post-throw-archive.json').read_text()),
      'saveAndRepoGuard':json.loads((run/'guard-after.json').read_text()),
      'preferences':json.loads((run/'preference-restoration.json').read_text()),
      'previewSha256':hashlib.sha256((doc/'01-safe-brine-throw-preview.png').read_bytes()).hexdigest()}
(doc/'observations.json').write_text(json.dumps(data,indent=2)+'\n')
print('native plus real play',data['nativeTests'])
