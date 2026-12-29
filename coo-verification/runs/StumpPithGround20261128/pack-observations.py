from pathlib import Path
import hashlib
import json
import xml.etree.ElementTree as ET

run=Path(__file__).resolve().parent
def obj(name):
    data=json.loads((run/(name+'.json')).read_text())
    return data.get('data',{}).get('result',data)
def counts(name):
    path=run/(name+'.xml')
    root=ET.parse(path).getroot()
    return {**{k:int(root.attrib[k]) for k in ('passed','failed','skipped','inconclusive')},
        "sha256":hashlib.sha256(path.read_bytes()).hexdigest(),
        "exceptions":{row.get('name'):row.findtext('failure/message') or row.findtext('reason/message') for row in root.findall('.//test-case') if row.get('result')!='Passed'}}
records=['source-pin','before-harvest','ripe-prismreed-actions','after-harvest','atlas-from-stump','arrived-sill',
         'at-provisioner','oil-purchase-quote','oil-ordinary-payment','film-established','old-slick-reader',
         'new-before-wick','new-slick-reader','new-wick-action','after-ordinary-wick','new-dry-reader',
         'after-footing','fresh-crossed','baseline-stop','final-stop','guard-after','preference-restoration',
         'final-environment']
optional=['live-stocked-pool-before','live-stocked-pool-with-oil','stocked-pool-oil-reader',
         'stocked-pool-actions-oiled','live-stocked-pool-after-inspection']
data={"scope": "Flat Editor on Apple M5. Native GameBootstrap Continue, ordinary gameplay controls and isolated earned saves. The oil film was player-laid.",
    "observations":{name:obj(name) for name in records},
    "stockedPoolCounter":{name:obj(name) for name in optional if (run/(name+'.json')).exists()},
    "privateArchives":{name:json.loads((run/'archives'/name/'receipt.json').read_text()) for name in ('Harvested','LiveIngredients','BeforeWick','Crossed')},
    "tests":{name:counts(name) for name in ('red','stale-red','final-green')}}
(run/'observations.json').write_text(json.dumps(data,indent=2)+'\n')
