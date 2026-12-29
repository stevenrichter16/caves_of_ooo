from pathlib import Path
import hashlib,json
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

keys=('tine-purchase-before','tine-scraper-price','tine-purchase-paid','tine-to-stair','tine-depth-one',
      'tine-d1-downstairs','survey-depth2',
      'old-behind-rock','old-scraper-packed','old-scraped-through-rock','new-behind-rock','new-scraper-behind-rock',
      'new-unchanged-behind-rock','source-from-clear-side','new-visible-pack-scrape','new-pack-scrape-paid',
      'adjacent-source-menu','new-world-scrape-paid','fresh-scraper-continue')
archive={}
for p in sorted((root/'archives').glob('*/receipt.json')):
    record=receipt(p)
    for file,digest in record['files'].items():
        assert hashlib.sha256((Path(record['archive'])/file).read_bytes()).hexdigest()==digest,(p,file)
    archive[p.parent.name]=record['files']
body={'seed':2,'acquisition':'Ordinary archived InboundTine with no scraper; paid exact stock in live native game',
      'baseline':'c9a40dd4667e4284fcb7b33c29161f061ddeb48d','live':{k:receipt(root/(k+'.json')) for k in keys},
      'native':{n:xml(n) for n in ('red','final-exact')},'archives':archive,
      'guard':receipt(root/'guard-after.json'),'prefs':receipt(root/'preference-restoration.json')}
print(json.dumps(body,indent=2,ensure_ascii=False))
