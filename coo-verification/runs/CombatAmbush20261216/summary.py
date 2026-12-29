from pathlib import Path
import json,shutil,xml.etree.ElementTree as ET
r=Path(__file__).resolve().parent;d=Path("Docs")
folder=d/'Verification/MachineSystems/CombatAmbush20261216'
assert not folder.exists()
files=(r/'owned').read_text().splitlines()
t=ET.parse(r/'verified.xml').getroot()
assert t.get('passed')=='471' and t.get('skipped')=='1' and t.get('failed')=='0'
assert sum(c.get('name').startswith('Glowmaw_') and c.get('result')=='Passed' for c in t.iter('test-case'))==13
save=json.loads((r/'verified-traveler-save-compatibility.json').read_text())
assert save['tick']==24337 and len(save['worn'])==7 and len(save['inventory'])==32
assert (r/'results').read_text().count('Reload ')==4
key='## December 16 · Can the glowmaw strike before it drops?'
ref='[Play record and limits](Verification/MachineSystems/CombatAmbush20261216/README.md).'
notes={
'MACHINE-SYSTEMS-DESIGN':'A creature lying in wait owns its turn through the same pending behavior check used for an airborne stoop. While the glowmaw waits, ordinary hunting cannot move it or start an attack. The ceiling path to a landing must be clear of walls and sealed corners. Leaving one real opening can still allow an ambush.',
'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP':'A solid divider now gives useful cover from a ceiling ambush. The same glowmaw can still reach a clear landing through a side opening. Looking across the cave reveals the floor without naming a concealed creature.',
'MACHINE-SYSTEMS-EXECUTION-PLAN':'A real glowmaw on the floor below the stairs now drops before attacking. The controlled sealed case kept 27 HP, while the open path and gap each left 16. The private Mac run included four fresh encounter reloads and an isolated traveler. Final focused run passed 471 checks with one opt-in skip. The public app remains at fbe40f122.',
'PLAYER-ACTION-AUDIT-PLAN':'**Attempt.** Look toward the sandstone floor, then take the last step north. **Before.** A hidden attack drew Rejoinder and a bleeding message gave away the glowmaw before it dropped and attacked again. A sealed wall also let it land behind the traveler. **Fix.** Give the ambush the entire turn, wait for a reachable free landing and reveal before attacking. **Example.** A controlled wall left the traveler at 27 HP. Removing one block gave the creature a landing and its ordinary attack left 16 HP. **Coverage.** Real cave walk and three terrain comparisons, both Part orders, active peace, conversation, occupied and pinched landings. Four encounter reloads and a separate traveler copy.'}
draft={}
for name,text in notes.items():
 p=d/(name+'.md');a=p.read_text();assert key not in a
 section=key+'\n\n'+text+' '+ref+'\n\n'
 if name=='PLAYER-ACTION-AUDIT-PLAN':
  i=a.index('Can a glowmaw ambush the traveler through solid rock?');j=a.index('## December 16 · Which hand does the buckler protect?',i);assert j-i<450
  a=a[:i]+'During a fight, can an injured recruit step aside when asked? Compare following and Stay, an open retreat and a hazardous one, the next companion turn and Continue. Check what the player is promised first.\n\n'+section+a[j:]
 else:
  assert a.startswith('## December 16 · Which hand does the buckler protect?')
  a=section+a
 draft[p]=a
readme="""# Can a glowmaw strike before it drops?

A traveler coming down the stairs at Overworld.12.3.2 walked 19 steps from (40,12) to (21,3). From there, L and three steps north in Look showed sandstone floor at (21,0). Escape and one real step north triggered the encounter. No actor, gear, effect or roll was supplied on this walk.

## The extra attack

On the old save, the creature’s ordinary brain ran before the part responsible for its ambush. While still invisible it moved from (21,0) to (22,1). On the next approach it missed, took 5 damage from Rejoinder and started bleeding. That message named it. Only then did it drop and attack again. A second counter left it at 5 of 14 HP.

![The old log shows an attack and Rejoinder, then the warning and a second attack.](1-before.png)

The ambush now uses the existing pending behavior check. This keeps the creature at its lure until the drop and gives it one attack action after revealing itself. That action still uses ordinary hand and reaction rules. On the final walk the traveler saw the drop first, then took 16 damage and lost 1 more HP to bleeding. A previous corrected attempt missed and drew a single counter. The natural rolls varied. No damage comparison relies on those rolls.

![Look at the actual hiding place shows sandstone floor.](2-look.png)

![The glowmaw has landed above the traveler. The log announces its drop before it hits.](3-reveal.png)

## When the traveler has cover

A second problem needed a separate comparison. Could a glowmaw land through an unbroken wall because there was empty floor behind the player? We restored the same approach at tick 9580 and returned the same creature to its original (21,0) perch. We set its random seed to 43. In each branch the player stepped from (21,3) to (21,2). For the wall we added sandstone on row 1 from x=18 through 23. For the gap we left out the block at (20,1).

| Passage | Previous landing | Current landing | Traveler HP before and after the fix |
| --- | --- | --- | --- |
| Open | (21,1) | (21,1) | 16 both times |
| Side opening | (20,1) | (20,1) | 16 both times |
| Sealed | (21,3), behind the traveler | Remains hidden at (21,0) | 16 then 27 |

The open and gap runs kept their first miss, 4 damage from Rejoinder and an 11 damage hit from the other hand. That second hand is a legal part of the same attack. The earlier hidden attack was a whole extra action.

![Before the fix the creature landed behind the traveler through a sealed divider.](4-through-wall.png)

![With the same wall in place the traveler now has 27 HP. The glowmaw remains above the wall.](5-blocked.png)

## Checks and limits

- First run had three failing cases and 20 passing controls. Independent review asked about peace, conversation and an occupied landing. Those three additional cases failed before the guards changed. A sealed diagonal corner already passed. All 13 glowmaw cases passed in the final focused run of 471 passes, one optional generator skipped and no failures.
- The actor checks its short path to the landing instead of using sight of the traveler. Walls, closed doors and sealed diagonal corners block it. Solid objects and other creatures on the landing block it too. A temporary truce uses the normal goal clock. No new saved fields or part ordering requirements.
- Fresh Continue and a second save matched the player’s position, HP, pack and worn items plus the glowmaw’s identity, position, visibility, drop and lure on all four outcomes. After another wait it stayed hidden behind the wall. Previously revealed creatures did not ambush again. On the next ordinary enemy turn, the traveler survived with 7 HP in the gap trial and died in the open and natural trials. Both deaths left the prior private saves intact. The separate traveler copy matched at tick 24337 with 32 pack entries and seven worn items. Four original save and backup hashes matched.
- Independent design review challenged using sight to model a ceiling route. Independent source review checked both follow-up guards. Gameplay review covered the initial corrected walk and terrain comparisons. The final walk and controls were replayed after those guards. An opening the creature can use is a better test of physical access than line of sight alone.
- Private Apple silicon Mac player with keyboard input. The terrain comparisons were controlled. This does not test every cave, establish how noticeable the light is, or cover every hidden status message. No public build, full regression, Intel run or performance claim.
"""
for f,a in draft.items():f.write_text(a);files.append(str(f))
folder.mkdir()
(folder/'README.md').write_text(readme);files.append(str(folder/'README.md'))
for src,name in [('firstwalk/first','1-before'),('earned/look','2-look'),('earned/first','3-reveal'),('old-sealed/first','4-through-wall'),('last-sealed/first','5-blocked')]:
 p=folder/(name+'.png');shutil.copyfile(r/(src+'.png'),p);files.append(str(p))
assert len(files)==len(set(files))==12
(r/'all').write_text('\n'.join(files)+'\n')
