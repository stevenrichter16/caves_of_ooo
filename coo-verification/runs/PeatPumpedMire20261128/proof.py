from pathlib import Path
import json
import xml.etree.ElementTree as E
root=Path(__file__).resolve().parent

def receipt(file):
    d=json.loads(file.read_text())
    return d.get('data',{}).get('result',d)

def xml(name):
    d=E.parse(root/(name+'.xml')).getroot()
    return {'counts':{k:int(d.get(k)) for k in ('total','passed','failed','skipped','inconclusive')},
        'nonpass':[{"name":c.get('name'),"result":c.get('result'),"message":c.findtext('failure/message')}
                   for c in d.findall('.//test-case') if c.get('result')!='Passed']}

keys=('prep-start','prep-packed','sill-offcut-and-salvage-quote','sill-spike-quote','before-pump-forge','sill-pump-forged',
      'before-stroke','exact-inlet-menu','stroke-paid','output-fill-menu','outlet-filled-and-retired','cleared-shortcut-crossed',
      'pumped-mire-ready','pumped-mire-clay-paid','pumped-residue-menu','pumped-mire-oil-paid','pumped-oil-torch-dark',
      'pumped-oil-refuel-menu','exact-torch-refueled','pumped-fresh-continue')
evidence={'seed':65,'acquisition':'Ordinary retained Recovered3020, local locker and trade at Sill',
          'runtimeBase':'87210242e09f9b8a63c3aac28f443d8500f805ef',
          'live':{k:receipt(root/(k+'.json')) for k in keys if (root/(k+'.json')).is_file()},
          'native':{n:xml(n) for n in ('red-pump-controller-rerun','final')},
          'archives':{p.parent.name:receipt(p)['files'] for p in sorted((root/'archives').glob('*/receipt.json'))},
          'protected':receipt(root/'guard-after.json'),'preferences':receipt(root/'preference-restoration.json')}
print(json.dumps(evidence,indent=2,ensure_ascii=False))
