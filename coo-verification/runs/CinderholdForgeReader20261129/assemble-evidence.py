from pathlib import Path
import hashlib
import json
import sys
import xml.etree.ElementTree as et

run=Path(__file__).resolve().parent
results=run.parent.parent/'results'
document=Path(sys.argv[1]).resolve()
read=lambda name: json.loads((run/(name+'.json')).read_text())['data']['result']
receipt=lambda name: et.parse(results/(name+'.xml')).getroot()
base=receipt('peat-oil-reader-final2-20261129')
final=receipt('forge-reader-final-20261129')
old=receipt('forge-reader-red-confirmed-20261129')
trace=receipt('torch-custody-observed-20261129')
names=lambda r:{case.attrib['fullname'] for case in r.iter('test-case')}
count=lambda r:{k:int(r.attrib[k]) for k in ('total','passed','failed')}
before=read('forge-before')
after=read('forge-after')
overview=read('forge-overview')
details=read('forge-details')
restored=read('forge-overview-restored')
assert before==after and overview==restored
assert names(base)<=names(final)
assert int(final.get('failed'))==0 and int(final.get('passed'))>=480
menu=read('forge-world-action')
case=next(x for x in trace.iter('test-case') if x.get('name','').endswith('("Torch")'))
raw=case.findtext('failure/message').strip()
assert 'owned=True, inPack=False, equipped=True, stack=1' in raw and 'Item is already equipped' in raw
out={
    'privateGameBootstrapContinue':read('forge-fork-continue'),
    'nativeOverview':overview,
    'nativeMenu':{'target':menu['target'],'selectableActions':[r for r in menu['rows'] if r['Command'] in {'CraftKit','Examine'}]},
    'details':{'pages':details['count'],'notes':next(s for s in details['sections'] if s['Heading']=='Use notes'),'flavor':next(s for s in details['sections'] if s['Heading']=='Description')},
    'stateBefore':before,
    'stateAfter':after,
    'overviewRestoredExactly':overview==restored,
    'redGuide':count(old),
    'torchTrace':raw,
    'broadRegression':{**count(final),'retainedPriorCases':len(names(base)),'addedCases':len(names(final)-names(base))},
    'saveAndRepoGuard':json.loads((run/'guard-after.json').read_text()),
    'preferences':json.loads((run/'preference-restoration.json').read_text()),
    'captureSHA256':{p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in sorted(document.glob('*.png'))}
}
(document/'observations.json').write_text(json.dumps(out,indent=2)+'\n')
print(out['broadRegression'])
