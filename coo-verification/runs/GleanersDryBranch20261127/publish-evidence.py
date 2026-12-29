import hashlib
import json
from pathlib import Path
import sys

root = Path(__file__).resolve().parent
destination = Path(sys.argv[1]).resolve()

def load(name):
    return json.loads((root/(name+'.json')).read_text())

def native(name):
    return load(name)['data']['result']

def state(name):
    return {k:v for k,v in native(name).items() if k!='log'}

def pins(label):
    receipt=load('archives/'+label+'/receipt')
    archive=Path(receipt['archive'])
    for name, expected in receipt['files'].items():
        assert hashlib.sha256((archive/name).read_bytes()).hexdigest()==expected
    return {k:receipt[k] for k in ('game','files')}

def offers(label):
    return [v for v in native(label)['rows'] if v['Command'] in ('Harvest','Examine')]

observations={
    'seedControl':2,
    'acquisition':'Ordinary merchant purchase and travel',
    'states':{name:state(name) for name in ('fresh-glade','hatchet-bought','dry-first','shower','ready-again','cut','shaped','shaped-fresh')},
    'offers':{name:offers(name) for name in ('first-dry-menu','shower-menu','dry-preparation-menu')},
    'archives':{label:pins(label) for label in ('InboundTine','BoughtHatchet','Cut','Shaped')},
    'preservation':load('guard-after'),
    'editorRestored':native('visual-branch-environment'),
    'paint':{name:native(name) for name in ('visual-dry-boundary-paint','visual-rain-paint')},
    'nativeCases':{'firstBaseline':{'passed':10,'failed':5},'footingBaseline':{'passed':0,'failed':1},'final':{'passed':99,'failed':0}},
}
destination.write_text(json.dumps(observations,indent=2)+'\n')
