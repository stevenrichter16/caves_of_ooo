import hashlib
import json
from pathlib import Path
import sys

root = Path(__file__).resolve().parent
out = Path(sys.argv[1]).resolve()

def read(name):
    return json.loads((root/(name+'.json')).read_text())

def live(name):
    return read(name)['data']['result']

def state(name):
    result = live(name)
    return {k:result[k] for k in ('zone','x','y','tick','hp','player','seed','gas','equipped','bellows')
            } | {'fanMessages': result.get('fanMessages',[])}

def pins(label):
    entry = read('archives/'+label+'/receipt')
    save = Path(entry['archive'])
    for name,digest in entry['files'].items():
        assert hashlib.sha256((save/name).read_bytes()).hexdigest()==digest
    return {k:entry[k] for k in ('game','files')}

def world_offer(name):
    return [row for row in live(name)['rows'] if row['Command'].startswith('FanGas|')]

data={
    'matchSource':'BellowsMarshGas20261127/Thick',
    'controlledItems':{'fan':live('supplied-fan'),'earlierBellows':'23320'},
    'play':{name:state(name) for name in ('fan-ready','wait-before','wait-after','thin-final-before',
        'thin-after','matched-thin-fresh-final','thin-final-after','thin-final-fresh','clear-final-before','clear-final-after','clear-final-fresh')},
    'display':{name:world_offer(name) for name in ('thin-final-menu','clear-final-menu')},
    'archives':{label:pins(label) for label in ('Thick','FanReady','AfterFan','PolishedThin','ClearReady','PolishedClear')},
    'finalEditor':live('thin-final-reload-environment'),
    'preservation':read('guard-after'),
    'native':{'previewRed':{'passed':0,'failed':2},'polished':{'passed':171,'failed':0,'skipped':0}},
}
if (root/'controlled-clear-density.json').is_file():
    data['clearDensityControl']=live('controlled-clear-density')
out.write_text(json.dumps(data,indent=2)+'\n')
