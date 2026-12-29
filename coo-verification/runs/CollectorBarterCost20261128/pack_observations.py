import json,hashlib,shutil,sys,xml.etree.ElementTree as E
from pathlib import Path
r=Path(__file__).resolve().parent
d=Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CollectorBarterCost20261128')
def raw(n):
    return json.loads((r/(n+'.json')).read_text())['data']['result']
def sha(f):
    return hashlib.sha256(f.read_bytes()).hexdigest()
def counts(n):
    a=E.parse(r/n).getroot()
    return {k:int(a.get(k)) for k in ('total','passed','failed','skipped','inconclusive')}
def archive(n):
    a=json.loads((r/'archives'/n/'receipt.json').read_text())
    p=Path(a['archive'])
    assert all(sha(p/n)==h for n,h in a['files'].items())
    return {'label':n,'archive':str(p),'files':a['files']}
states={n:raw(n) for n in ('field-first-visit','inside-court','ordinary-ready-with-food','old-paid',
    'new-no-food-before','new-no-food-after','new-paid','fresh-paid')}
assert all(i==states['new-no-food-after'][k] for k,i in states['new-no-food-before'].items() if k!='log')
assert all(i==states['fresh-paid'][k] for k,i in states['new-paid'].items() if k!='log')
assert all(i==states['new-paid'][k] for k,i in states['old-paid'].items() if k!='log')
for src,name in {'01-needs-food.png':'needs-food.png','02-one-food.png':'one-portion.png'}.items():
    shutil.copy2(r/'screens'/src,d/name)
guard=json.loads((r/'guard-after.json').read_text()); assert all(not g['changed'] for g in guard.values())
source=json.loads((r/'source-pin.json').read_text())
assert all(sha(Path(source['checkpoint'])/n)==h for n,h in source['sha'].items())
end=raw('final-editor'); assert not end['playing'] and end['saveRoot'] is None and not end['ownedKeyboard']
tested={n:counts(n) for n in ('red.xml','green.xml','visibility-green.xml','rollback-red.xml','final-green.xml')}
assert tested['final-green.xml']['failed']==0 and tested['final-green.xml']['passed']==92
evidence={'baseline':sys.argv[1], 'sourceSave':source,'seed':64,'state':states,
    'menus':{n:raw(n) for n in ('old-offer','new-no-food-menu','new-paid-menu','new-after-exchange') if (r/(n+'.json')).is_file()},
    'saveFiles':[archive(n) for n in ('CollectorArrival','BarterReady','OldBartered','FinalBartered')],
    'tests':tested,'preservation':{'files':guard,'editor':end,'preferences':json.loads((r/'preference-restoration.json').read_text())},
    'scope':'Ordinary Unity Editor travel, native actor pickup, barter, dropped-food refusal and Continue on Apple M5. Native unit fixtures cover deposit and hidden visibility controls.'}
(d/'observations.json').write_text(json.dumps(evidence,indent=2,ensure_ascii=False)+'\n')
