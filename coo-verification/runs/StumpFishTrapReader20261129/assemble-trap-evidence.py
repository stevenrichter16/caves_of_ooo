from pathlib import Path
import hashlib
import json
import sys
import xml.etree.ElementTree as et

run=Path(__file__).resolve().parent
doc=Path(sys.argv[1]).resolve()
results=run.parent.parent/'results'
receipt=lambda name:et.parse(results/(name+'.xml')).getroot()
summary=lambda r:{key:int(r.attrib[key]) for key in ('total','passed','failed','skipped','inconclusive')}
names=lambda r:{x.get('fullname') for x in r.iter('test-case')}
red=receipt('fish-trap-guide-final-red-20261129')
old=receipt('forge-reader-final-20261129')
end=receipt('fish-trap-guide-final-20261129')
assert names(old)<=names(end)
assert end.get('failed')=='0' and end.get('skipped')=='0'
read=lambda n:json.loads((run/(n+'.json')).read_text())['data']['result']
out={}
for name in ('placed','carried'):
    before=read(name+'-before')
    after=read(name+'-after')
    first=read(name+'-overview')
    restored=read(name+'-overview-restored')
    assert before==after and first==restored
    out[name]={'continue':read(name+'-fork-continue'),'state':before,'beforeAfterIdentical':True,
               'overview':first['lines'],'overviewRestoredExactly':True,
               'useNotes':next(s for s in read(name+'-details')['sections'] if s['Heading']=='Use notes')}
out['placed']['actions']=[row for row in read('placed-trap-menu')['rows'] if row['Command'].startswith(('TakeTrapFish','TakeUp|','MovePick|'))]
out['carried']['actions']=read('carried-item-menu')['actions']
out['archivePins']=json.loads((run/'archive-pins.json').read_text())
archive=run.parent.parent/'checkpoints/FishActivity20261127'
game='50e670c30b6d48feb82756df64bd1cbc'
for label,files in out['archivePins'].items():
    for name,digest in files.items():
        assert hashlib.sha256((archive/label/game/name).read_bytes()).hexdigest()==digest
out['red']=summary(red)
out['final']={**summary(end),'priorCasesVerified':len(names(old)),'addedCases':len(names(end)-names(old))}
out['saveAndRepoGuard']=json.loads((run/'guard-after.json').read_text())
out['preferences']=json.loads((run/'preference-restoration.json').read_text())
out['captures']={f.name:hashlib.sha256(f.read_bytes()).hexdigest() for f in sorted(doc.glob('0[1-4]*.png'))}
(doc/'observations.json').write_text(json.dumps(out,indent=2)+'\n')
print(out['final'])
