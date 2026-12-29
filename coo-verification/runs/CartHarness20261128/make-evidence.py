from pathlib import Path
from xml.etree import ElementTree as xml
import json,shutil,hashlib
run=Path(__file__).resolve().parent
dest=Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CartHarness20261128')
def load(name):
    body=json.loads((run/(name+'.json')).read_text())
    return body.get('data',{}).get('result',body)
def manifest(name):
    data=json.loads((run/'archives'/name/'receipt.json').read_text())
    return {'game':data['game'],'files':data['files']}
def suite(p):
    result=xml.parse(run/(p+'.xml')).getroot()
    return {name:int(result.get(name)) for name in ('total','passed','failed','skipped')}
names=('fresh-cart-zone','wounded-at-cold-cart','ordinary-healing-0','ordinary-healing-1','cart-cold-menu',
       'after-native-cut','sill-after-cart-salvage','leather-binding-selected','leather-binding-made','fresh-binding-continue',
       'cold-before-fire','torch-equipped','fire-chars-harness','burning-cart-actions','doused-charred-harness',
       'reader-after-dousing','fresh-charred-continue')
data={name:load(name) for name in names}
data.update(source=load('source-pin'),nativeRedWithoutInstallHook=suite('red'),nativeEditMode=suite('green'),
    archives={label:manifest(label) for label in ('ColdHarness','BoundInSill','CharredAfterDousing')},
    preservation=load('guard-after'))
dest.mkdir(parents=True,exist_ok=True)
for name in ('01-loose-harness','02-cut-option','03-trimmed-harness','04-binding-recipe','05-doused-harness'):
    file=run/'screens'/(name+'.png')
    assert file.is_file(),file
    shutil.copy2(file,dest/file.name)
(dest/'observations.json').write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n')
print({key:(data[key]['tick'],data[key]['hp']) for key in names if 'hp' in data[key]})
