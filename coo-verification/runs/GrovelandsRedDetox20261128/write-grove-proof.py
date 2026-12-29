import hashlib
import json
import shutil
from pathlib import Path

run=Path(__file__).resolve().parent
docs=Path('/Users/steven/caves-of-ooo/Docs')
relative='Verification/MachineSystems/GrovelandsRedDetox20261128'
dest=docs/relative
def read(name):
    return json.loads((run/(name+'.json')).read_text())['data']['result']

names=('fen-start','fen-before-harvest','fen-after-harvest','sill-still-ready','sill-detox-before','sill-detox-paid',
       'clean-brew-preview','clean-brew-paid','raw-brew-preview','after-unpaid-raw-preview',
       'fresh-cleansed-tonic','healing-before','healing-after')
d={name:read(name) for name in names}
raw=d['fen-after-harvest']['items'][0]
clean=next(i for i in d['clean-brew-paid']['items'] if i['healing']=='2d4')
paid=d['healing-after']
assert raw['id']=='51783' and raw['count']==2 and clean['id']=='51814'
assert paid['hp']==40 and all(i['id']!=clean['id'] for i in paid['items'])
assert d['raw-brew-preview']['preview']['IsValid'] and 'healing' not in d['raw-brew-preview']['preview']['Properties'].lower()
assert d['fresh-cleansed-tonic']['items']==d['clean-brew-paid']['items']
assert all(not group['changed'] for group in json.loads((run/'guard-after.json').read_text()).values())

dest.mkdir()
screens=('01-fen-harvest','02-still-detox-preview','03-cleansed-brew-preview','04-raw-brew-preview','05-drank-cleansed-tonic')
for name in screens:
    shutil.copy2(run/'screens'/f'{name}.png',dest/f'{name}.png')
observation={'runtime':'cbfd12321d49237d50d9809298b1f6b86295720c','ordinaryGameBootstrap':True,'seed':65,
             'states':d,'normalFiles':json.loads((run/'guard-after.json').read_text()),
             'preferences':json.loads((run/'preference-restoration.json').read_text()),
             'screens':{name:hashlib.sha256((dest/f'{name}.png').read_bytes()).hexdigest() for name in screens}}
(dest/'observations.json').write_text(json.dumps(observation,indent=2)+'\n')
(dest/'README.md').write_text("""# Grovelands red growth to mending tonic

An earned seed 65 Continue began in the Fen with 38 of 40 HP. Three
ordinary steps reached the visible red growth. Harvest at tick 4060
spent the original source 51714 and yielded two grove-red in one stack.
The usual atlas route brought the same material to Sill still 7412.
No goods, time, movement or healing were supplied by the harness.

Near the still, the Pack Recipes page showed the exact one-fruit price
and the cleansed pulp. One action paid a fruit and left the original
stack with one unit. The pulp had Vital 2 and no Toxic property. The
usual Brew page made a mending tonic with a 2d4 healing payload from
that pulp. The raw fruit's mix preview offered no healing. Previewing
and closing kept the same material amounts and game time.

Fresh Continue preserved the exact unspent fruit, new tonic, position,
turn and 38 HP. Selecting Drink on that tonic removed it from the pack
and restored the traveler to 40 HP. The second fruit stayed available.

[Source](01-fen-harvest.png) · [Detox recipe](02-still-detox-preview.png) ·
[Cleansed brew](03-cleansed-brew-preview.png) · [Raw mix comparison](04-raw-brew-preview.png) ·
[Healed traveler](05-drank-cleansed-tonic.png) · [Recorded values](observations.json)

The remaining discoverability gap is at the red growth. Its original
Examine gives the local warning about eating it. A short, source-guarded
reader hint could also identify the already supported still route. The
recipe and brew already show their costs and outputs. This pass verifies
existing behavior in the Editor and changes no recipe, balance or runtime.
""")
link=f'[Actual Fen source, Sill still and mending tonic]({relative}/README.md)'
include=(
    ('MACHINE-SYSTEMS-EXECUTION-PLAN.md',None,
     '**Fen grove-red becomes mending tonic at Sill — November 28, 2026, America/Chicago.**\n'
     'Finite source 51714 supplied two fruit. One went through the original\n'
     'Sill still and normal Brew, with the raw preview missing healing.\n'
     'Fresh Continue kept the exact 2d4 tonic and one raw fruit. Drinking\n'
     'the tonic spent it and healed 38→40. Existing runtime in the Editor.\n'
     'The source’s reader still omits the optional still route.\n'),
    ('MACHINE-SYSTEMS-DESIGN.md',None,
     '**A finite regional reagent has a still and ordinary brewing route.**\n'
     'One harvested Fen grove-red becomes cleansed pulp beside the Sill\n'
     'still. The pulp then makes a mending tonic through ordinary Brew.\n'
     'The unprocessed reagent retains its toxicity and lacked healing\n'
     'in the matching single-reagent preview. This did not change the\n'
     'available ordinary healing services or supplies.\n'),
    ('WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md','## Work queue and evidence\n\n',
     'For #31–#40, an actual Fen harvest reached the normal Sill still and\n'
     'the existing detox recipe. A paid fruit and ordinary brewing made\n'
     'a 2d4 tonic. Its effect, exact custody and the refusal to spend the\n'
     'remaining raw material separate safe processing from a raw preview.\n'))
for name,anchor,prefix in include:
    p=docs/name
    prior=p.read_text()
    entry=prefix+link+'\n\n'
    if anchor:
        assert prior.count(anchor)==1
        prior=prior.replace(anchor,anchor+entry,1)
    else: prior=entry+prior
    p.write_text(prior)
