from footing import *
from walk import walk

walk(71,18,'walk-to-unlit-approach')
before=call('quartz-state','quartz-dark-before')
assert (before['x'],before['y'])==(71,18) and not before['placed']
snap('01-dark-before')
m=select_ground('LeftArrow','quartz-ground-actions')
if not any(r['Command'].startswith('CrackQuartz|') for r in m['rows']):
    choose(m,'PickCell')
    m=call('world-actions','quartz-ground-cell')
row=next(r for r in m['rows'] if r['Command'].startswith('CrackQuartz|') and r['Command'].split('|')[4:6]==['70','18'])
snap('02-placement-choice')
choose(m,row['Command'])
back_out()
after=call('quartz-state','quartz-lit-same-position')
assert (after['x'],after['y'])==(71,18) and sum(i['n'] for i in after['quartz'])==sum(i['n'] for i in before['quartz'])-1
assert len(after['placed'])==1 and after['placed'][0]['enabled'] and (after['placed'][0]['x'],after['placed'][0]['y'])==(70,18),after['placed']
snap('03-lit-same-position')
keys('LeftArrow')
left=call('quartz-state','walked-onto-lit-path')
assert (left['x'],left['y'])==(70,18) and left['placed'][0]['id']==after['placed'][0]['id'],left['placed']
snap('04-walked-onto-lit-path')
keep('QuartzLit')
print(after['placed'],left['placed'],flush=True)
