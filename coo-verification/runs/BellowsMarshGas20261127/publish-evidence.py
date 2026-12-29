from pathlib import Path
import hashlib,json,re,sys,xml.etree.ElementTree as ET
base=Path('/Users/steven/coo-verification')
root=base/'runs/BellowsMarshGas20261127'
required=('brine-before','supplied-exact-tool','approach-source','emitting-0','emitting-1','thick-cloud-world','thick-click-refused','Thick-fresh','thick-bellows-reader','after-reader','thick-final-menu','after-push','gas-publish-trace','Pushed-fresh','bellows-editor-restored')
optional=('source-doused','second-emitter-adjacent','second-emitter-menu')
def read(label):
    return json.loads((root/(label+'.json')).read_text())['data']['result']
sources={name:read(name) for name in required}
for name in optional:
    if (root/(name+'.json')).exists(): sources[name]=read(name)
for prefix in ('gas-thinning-','eligible-push-'):
    for f in sorted(root.glob(prefix+'*.json')):
        sources[f.stem]=read(f.stem)
saved={}
for label in ('Thick','Pushed'):
    files=sorted((base/'checkpoints'/root.name/label).glob('*/Quick.*'))
    assert len(files)==4,files
    saved[label]={'folder':str(files[0].parent),'metadata':json.loads(next(f for f in files if f.name=='Quick.json').read_text()),'sha256':{f.name:hashlib.sha256(f.read_bytes()).hexdigest() for f in files}}
def native(name):
    p=base/'results'/name
    doc=ET.parse(p.with_suffix('.xml')).getroot()
    return {'counts':{k:int(doc.get(k) or 0) for k in ('total','passed','failed','inconclusive','skipped')}, 'compilerErrors':len(re.findall(r'error CS[0-9]+',p.with_suffix('.log').read_text(errors='replace'))),'xml':str(p.with_suffix('.xml'))}
native_names=('bellows-visible-gas-red-20261127','bellows-exact-gas-owner-red-20261127','bellows-visible-gas-exact-20261127')
data={'scope':'Native Flat Editor from the earlier ordinary Brine Camp save. One canonical HandBellows supplied. Actual torch, ordinary gas drift and native menus. The first thick comparison precedes the exact cell guard. The final F1, C-menu and push play use the revised code.',
 'play':sources,'checkpoints':saved,'native':{name:native(name) for name in native_names},'preservation':json.loads((root/'guard-after.json').read_text())}
Path(sys.argv[1]).write_text(json.dumps(data,indent=2,ensure_ascii=False)+'\n')
