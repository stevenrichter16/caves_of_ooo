import hashlib
import json
import shutil
from pathlib import Path

run = Path(__file__).resolve().parent
docs = Path('/Users/steven/caves-of-ooo/Docs')
directory = docs/'Verification/MachineSystems/LampwellQuartzReach20261128'
directory.mkdir()
screens = ('01-dark-before', '02-placement-choice', '03-lit-same-position', '05-fresh-continue', '06-expired-same-position')
for name in screens:
    shutil.copy2(run/'screens'/f'{name}.png', directory/f'{name}.png')

def read(name):
    return json.loads((run/f'{name}.json').read_text())['data']['result']

def points(state):
    return {(i['x'],i['y']):i for i in state['samples']}

def compare(a,b):
    first,second = points(a),points(b)
    common = first.keys() & second.keys()
    return {'cells': len(common),
            'visibleAtBoth': sum(first[p]['visible'] and second[p]['visible'] for p in common),
            'visibilityChanges': sum(first[p]['visible'] != second[p]['visible'] for p in common),
            'brighter': sum(second[p]['brightness']-first[p]['brightness']>1e-5 for p in common),
            'dimmer': sum(first[p]['brightness']-second[p]['brightness']>1e-5 for p in common)}

def describe(s):
    return {k:v for k,v in s.items() if k!='samples'}

names = ('old-lampwell-depth3','lampwell-depth2-arrival','natural-vein-before','quartz-gathered','quartz-dark-before',
         'quartz-lit-same-position','walked-onto-lit-path','fresh-quartz-restored','quartz-after-wait-14',
         'quartz-after-wait-13','quartz-after-wait-1')
states = dict((n, read(n)) for n in names)
before,after = [states[n] for n in ('quartz-dark-before','quartz-lit-same-position')]
moved,fresh,expired = [states[n] for n in ('walked-onto-lit-path','fresh-quartz-restored','quartz-after-wait-1')]
placed = compare(before, after)
removed = compare(fresh, expired)
assert placed == {'cells':210,'visibleAtBoth':166,'visibilityChanges':0,'brighter':49,'dimmer':0}, placed
assert moved == fresh and removed['dimmer']==49 and removed['visibilityChanges']==0
guard = json.loads((run/'guard-after.json').read_text())
environment = read('final-environment')
print(environment)
r = {'runtimeRevision':'b951053a2a09542ad88e942f36b4c356c5c08d1b','editorPlay':True,'worldSeed':65,
     'phases':{n:describe(s) for n,s in states.items()},'placementComparison':placed,'expiryComparison':removed,
     'litGroundAt70_18':{'beforePlacement':points(before)[70,18]['brightness'],
                         'afterPlacement':points(after)[70,18]['brightness'],
                         'afterExpiry':points(expired)[70,18]['brightness']},
     'freshContinueMatchedAllCapturedFieldsIncluding210Cells':moved==fresh,
     'normalFileCheck':guard,'preferences':json.loads((run/'preference-restoration.json').read_text()),
     'editorAfterStop':environment,
     'imageSha256':{f'{n}.png':hashlib.sha256((directory/f'{n}.png').read_bytes()).hexdigest() for n in screens}}
(directory/'observations.json').write_text(json.dumps(r,indent=2)+'\n')
(directory/'README.md').write_text("""# Lampwell quartz lights a passage

An ordinary seed 65 Continue started on the third depth at tick 8890.
The traveler climbed the existing stairs and walked to vein 68557 on
the second depth. Harvest at tick 9250 removed the finite vein and
put two Glow-Quartz in one pack stack. The traveler had a small innate
light and carried no worn light.

The player stood at (71,18), opened Interact to the west and chose
**Crack quartz light**. At tick 9280 one mineral became a stationary
light at (70,18), with 29 of its 30 turns left. At the same player
position, 49 sampled cells became brighter and the 166 visible cells
stayed the same. At the source the brightness rose from 0.55 to 1.00
on the game's 0–1 scale. At (68,18), two steps beyond the source, it
rose from 0.42 to 0.78. The ordinary game frame showed the light where
it was placed. The second piece remained available for other uses.

[Before placement](01-dark-before.png) · [Interact choice](02-placement-choice.png) · [After placement](03-lit-same-position.png)

The traveler walked onto the lit tile, saved and used Continue after
a fresh Editor launch of GameBootstrap. It restored the same crystal,
one unspent piece, 27 HP, 28 turns left, and all 210 measured cells.
Twenty-seven more waits left one turn. The next normal wait at tick 9570
removed the light and dimmed the same 49 cells. The square below the
traveler returned to 0.62 from their own light. The spent piece stayed spent.

[Fresh Continue](05-fresh-continue.png) · [Light expired](06-expired-same-position.png) · [Recorded values](observations.json)

Independent source and gameplay review checked the shared light
calculation and the stationary comparison. This is an ordinary test
of existing runtime in the Editor. It covers one vein and one active
passage. This pass did not add code, run a new package or measure
performance. The existing [Posy trial](../QuartzSupply20261122/README.md)
shows a different use for one piece at the Setting Bench.
""")
link = '[Earned Lampwell mineral, fixed-position light and expiry](Verification/MachineSystems/LampwellQuartzReach20261128/README.md)'
for file,anchor,prefix in (
    ('MACHINE-SYSTEMS-EXECUTION-PLAN.md',None,
     '**A finite Lampwell vein lights a passage — November 28, 2026, America/Chicago.**\n'
     'Earned seed 65 reached vein 68557 and harvested two Glow-Quartz. One\n'
     'piece brightened 49 cells in an actual passage. The 166 visible cells\n'
     'stayed the same. An ordinary step and fresh Continue retained light\n'
     '72085 with 28 turns. Normal waits removed it at tick 9570, dimming\n'
     'the same cells. One material remained. Editor evidence for existing\n'
     'runtime, with independent source and frame review.\n'),
    ('MACHINE-SYSTEMS-DESIGN.md',None,
     '**Glow-Quartz can be spent on temporary cave illumination.**\n'
     'A real Lampwell vein produced two pieces. Interact spent one to light\n'
     'a passage for 30 turns. It brightened visible ground without changing\n'
     'field of view. The light stayed where it was placed through movement\n'
     'and Continue. It dimmed the passage on normal expiry. The second\n'
     'piece could instead fund the existing Posy Setting Bench work.\n'),
    ('WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md','## Work queue and evidence\n\n',
     'For #36–#40, the usual Lampwell stairs and walking route reach a\n'
     'finite natural Glow-Quartz vein. The player can spend one piece\n'
     'in the passage for light that survives Continue and expires in\n'
     'game turns. The spare could fund Posy setting work. The route\n'
     'and light used ordinary travel, harvest and Interact.\n')):
    path=docs/file
    prior=path.read_text()
    entry=prefix+link+'\n\n'
    if anchor:
        assert prior.count(anchor)==1
        prior=prior.replace(anchor,anchor+entry,1)
    else:
        prior=entry+prior
    path.write_text(prior)
