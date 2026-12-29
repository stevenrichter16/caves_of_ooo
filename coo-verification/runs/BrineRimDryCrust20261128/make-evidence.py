from pathlib import Path
from xml.etree import ElementTree as xml
import hashlib,json,shutil
run=Path(__file__).resolve().parent
dest=Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/BrineRimDryCrust20261128')
dest.mkdir(parents=True,exist_ok=True)
def load(name):
    body=json.loads((run/(name+'.json')).read_text())
    return body.get('data',{}).get('result',body)
def manifest(name):
    data=json.loads((run/'archives'/name/'receipt.json').read_text())
    return {'game':data['game'],'files':data['files']}
def suite(p):
    result=xml.parse(run/(p+'.xml')).getroot()
    return {name: int(result.get(name)) for name in ('total','passed','failed','skipped')}
data={
    'source':json.loads((run/'source-pin.json').read_text()),
    'oldBaseline':load('original-rim'),
    'fixture':load('supplied-scraper'),
    'rain':load('rain-arrival'),
    'wetReader':load('wet-reader'),
    'wetMenu':load('wet-menu'),
    'fair':load('fair-after-wait'),
    'visibleWetControl':load('visual-wet'),
    'visibleDryControl':load('visual-dry'),
    'fairMenu':load('fair-menu'),
    'scraped':load('after-scrape'),
    'sillBeforePress':load('sill-before-press'),
    'recipe':load('selected-proofing-recipe'),
    'pressed':load('after-press'),
    'coatMenu':load('selected-buckler-coat'),
    'coated':load('after-coat'),
    'continued':load('fresh-after-coat'),
    'archives':{k:manifest(k) for k in ('ScrapedAtRim','CoatedAtRim')},
    'nativeRedNoInstallHook':suite('red'),
    'nativeEditMode':suite('green'),
    'preservation':json.loads((run/'guard-after.json').read_text()),
    'interruptions':[line.removeprefix('[Combat] ').strip() for line in (run/'stoop-interruption.log').read_text().splitlines() if line.startswith('[Combat] ') and ('brine crust' in line or 'sky-sari' in line)],
}
for name in ('01-wet-map','02-dry-flake','03-spent-rim','04-shock-proofing-recipe','05-coat-buckler'):
    file=run/'screens'/(name+'.png')
    assert file.is_file(), file
    shutil.copy2(file,dest/file.name)
(dest/'observations.json').write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n')
print({key: data[key]['tick'] for key in ('rain','fair','scraped','sillBeforePress','pressed','coated','continued')})
