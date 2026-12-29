from pathlib import Path
import hashlib,json,sys
import xml.etree.ElementTree as et

run=Path(__file__).resolve().parent
doc=Path(sys.argv[1]).resolve()
results=run.parent.parent/'results'
receipt=lambda name:et.parse(results/(name+'.xml')).getroot()
add=lambda r:{k:int(r.attrib[k]) for k in ('total','passed','failed','skipped','inconclusive')}
names=lambda r:{x.get('fullname') for x in r.iter('test-case')}
red=receipt('trough-reader-red-20261129')
before=receipt('fish-trap-guide-final-20261129')
final=receipt('trough-reader-final-20261129')
assert names(before)<=names(final)
assert int(final.get('failed'))==int(final.get('skipped'))==0
read=lambda name:json.loads((run/(name+'.json')).read_text())['data']['result']
def compact(d):
    return {**{k:d[k] for k in ('zone','position','tick','hp','maxHp','cold','trough','cap','capName','proof')},
            'supplies':[row for row in d['pack'] if row['ID'] in {'2175','2236','2243'}]}
def line(record,heading):
    return next(x for x in record['sections'] if x['Heading']==heading)
out={}
for label in ('missing','ready'):
    assert read(label+'-before')==read(label+'-after')
    first=read(label+'-overview')
    assert first==read(label+'-restored')
    assert first['count']==1
    out[label]={'state':compact(read(label+'-before')),'visible':first['lines'],'returnedToSameOverview':True}
assert read('proofed-state')==read('proofed-fresh-continue')==read('unpick-before')
out['workshopActions']={'preparation':'supplied installed trough and materials', 'press1':compact(read('press-1-outcome')),
    'press2':compact(read('press-2-outcome')),'applied':compact(read('proofed-state')),
    'freshContinue':compact(read('proofed-fresh-continue')),'unpicking':compact(read('unpick-after')),
    'unpickDetails':line(read('unpick-details'),'Use notes')['Text']}
stock=read('stock-observed')
out['ordinaryTinkerStock']={**stock, 'scope':'Exact loaded stock and price calculation. No trade was staged.'}
out['nativeRed']=add(red)
out['nativeFinal']={**add(final),'retainedPreviousCases':len(names(before)),'addedCases':len(names(final)-names(before))}
out['archivePins']=json.loads((run/'archive-pins.json').read_text())
for archive in out['archivePins'].values():
    for name,digest in archive['files'].items():
        assert hashlib.sha256((Path(archive['path'])/name).read_bytes()).hexdigest()==digest
out['archiveAfterProofing']=json.loads((run/'proofed-archive.json').read_text())
out['saveAndRepoGuard']=json.loads((run/'guard-after.json').read_text())
out['preferences']=json.loads((run/'preference-restoration.json').read_text())
out['captureSha256']={p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in sorted(doc.glob('0[1-4]*.png'))}
(doc/'observations.json').write_text(json.dumps(out,indent=2)+'\n')
print(out['nativeFinal'])
print({k:stock[k] for k in ('merchant','price','purse','stockHolder')})
