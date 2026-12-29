from pathlib import Path
import shutil,json,xml.etree.ElementTree as E,sys
r=Path(__file__).resolve().parent
d=Path('Docs')
out=d/'Verification/MachineSystems/CombatProtection20261216'
files=(r/'owned').read_text().splitlines()
assert not out.exists()
assert (r/'outcome-results').read_text().strip().endswith('Cancel kept both hands free.')
tests=E.parse(r/'accepted.xml').getroot()
assert tests.get('failed')=='0' and tests.get('skipped')=='1' and tests.get('passed')=='1238'
assert 'Checked 22 armor definitions across 25 placements, 3 outside hit locations.' in (r/'accepted.xml').read_text()
hero=json.loads((r/'rescue-final-save-compatibility.json').read_text())
assert '7 worn items' in (r/'replay.log').read_text()
assert 'AV varies by hit location' in ' '.join((r/'re-cover/stats.labels.txt').read_text().split())
topic='## December 16 · Which hand does the buckler protect?'
link='[Play record and limits](Verification/MachineSystems/CombatProtection20261216/README.md).'
nextcheck='Can a glowmaw ambush the traveler through solid rock? Compare an open chamber, a sealed wall and a gap. Check what the light and Look reveal, where it lands, the first strike and Continue on both sides of the drop.'
blurbs={
'MACHINE-SYSTEMS-DESIGN':'For hits that pick a body part, use the same eligible locations and effective armor for the roll and the player’s Equipment screen. Natural armor and Shatter apply at each location. Only the hit location gets credit for its gear. Dodge applies across the body. A slot that cannot be struck makes no protection claim.',
'MACHINE-SYSTEMS-EXECUTION-PLAN':'The private Mac player showed the same buckler protecting the left hand or the right. Five matched fights preserved their rolls, damage and turn costs. Five outcomes and a separate traveler copy survived Continue. The focused run passed 1,238 tests with one explicit skip. The public Mac still ends at fbe40f122.',
'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP':'In Gleaners’ yard a traveler deciding where to wear a buckler can see the exposed hand and torso while comparing gear. A covered hand took 3 damage in one matched exchange and the exposed hand took 4. Another pair dealt 8 either way. Armor affects the chance of penetration.',
'PLAYER-ACTION-AUDIT-PLAN':'**Attempt.** Move one buckler between hands before the scrabbler strikes. **Before.** F1 described local protection correctly. Equipment showed AV 1 in either hand, even though a torso hit met AV 0. **Change.** Show effective armor on each visible body part that can be hit. The Equipment header, sidebar and status give the range, with dodge separate. **Example.** An identical left-hand strike dealt 3 with the buckler on the left and 4 with it on the right. Another pair dealt 8 both ways. **Coverage.** Native checks covered 22 armor items in 25 valid placements, natural armor, Shatter and removal. Private play used one supplied buckler and controlled enemy rolls. Five outcomes and the separate traveler copy passed Continue.'
}
changes={}
for name,text in blurbs.items():
 f=d/(name+'.md');a=f.read_text()
 assert topic not in a
 block=topic+'\n\n'+text+' '+link+'\n\n'
 if name=='PLAYER-ACTION-AUDIT-PLAN':
  i=a.index('Check the Equipment armor rating');j=a.index('## December 16 · Where did the dagger land?',i);assert j-i<410
  a=a[:i]+nextcheck+'\n\n'+block+a[j:]
 else:
  assert a.startswith('## December 16 · Where did the dagger land?')
  a=block+a
 changes[f]=a
body=f"""# Which hand does the buckler protect?

A traveler in Gleaners’ dispatch yard opens Equipment beside a marlback scrabbler. F1 already explains where the buckler helps. The old header reported AV 1 in either hand and left the traveler to work out whether the next body hit would meet any armor.

Show the current armor next to each body part the game can hit. Leave dodge and the two hands’ attack roles visible. Use the lowest and highest values across all eligible locations in the header, sidebar and F2 status. Equal values collapse to one number. A position the player cannot currently equip still counts if it can be hit. Back and trinket slots on this traveler cannot be hit, so they have no AV label.

## What changed on screen

![Before the change the total read AV 1. The card showed where the buckler was worn.](1-before.png)

![The left hand now shows AV 1. The body and right hand show AV 0. Dodge is 8.](2-left.png)

![After Continue, the sidebar shows AV 0–1 and DV 8. The hit to the left hand left 37 HP.](3-left-hit.png)

![The same buckler on the right leaves the left hand at AV 0. Dodge is still 8.](4-right.png)

![The matching hit to the exposed left hand dealt 4, leaving 36 HP.](5-right-hit.png)

## Controlled comparison

The private GameBootstrap player used the yard from [the equipment check](../CombatGear20261216/README.md). We supplied one stock buckler, saved and used the same item in each branch. At tick 497 the traveler had 40 HP at (62,16) and a scrabbler at (63,16). We opened F1, then used Equipment and the manual placement menu in separate attempts. The right-hand torso comparison used a virtual controller for the final confirmation. Escape from the picker kept both hands free and spent no time.

We set the scrabbler’s random seed before waiting one turn. The normal enemy turn at 500 chose the location, accuracy, penetration and damage. We chose seed 364 to check a roll close enough for the armor to matter. In both runs the dagger rolled 18, adjusted to 17 against DV 8. The additional claw attempt in the covered branch missed. The unequipped traveler had DV 7. Either placement gave DV 8.

| Seed | Buckler | Location hit | Local AV | Penetrations | HP left at 507 |
| --- | --- | --- | ---: | ---: | ---: |
| 364 | Left | Left hand | 1 | 1 | 37 |
| 364 | Right | Left hand | 0 | 2 | 36 |
| 6 | Left or right | Left hand | 1 or 0 | 3 | 32 |
| 8 | Left or right | Body | 0 | 3 | 33 |
| 8 | Unequipped | Body | 0 | 3 | 33 |

The old and new players matched on the four hand comparisons and the left-equipped torso hit, including the combat log, hit rolls, penetration, time and remaining HP. A point of AV does not guarantee one less damage. The range is neither a probability nor a prediction about which part will be hit. This change does not give the player control of hit location.

## Verification and limits

- Five new checks initially failed with eleven passing controls. The final EditMode run passed 1,238 checks. The opt-in saved-part contract generator was skipped. We updated a previous expectation for leather armor to check both its unchanged fallback total of 3 and its displayed range of 0–3.
- Content checks exercised 22 armor definitions across 25 valid player placements, three outside normal hit locations. Tests also covered hidden locations, bodies without an eligible part, two-digit natural AV, Shatter Armor, removing gear, display fit and both hand roles. No save format or damage rule changed.
- Fresh processes continued the two 364 outcomes, one torso hit, the unequipped control and the cancelled picker. The observed tick, HP, position, nearby actors, equipment, pack and swing roles matched. A separate copy of the current traveler continued and saved again at tick {hero['tick']} with {len(hero['inventory'])} pack entries and seven worn items. The four original save and backup hashes matched.
- Independent design review asked for a matched hit and a torso control. Source review checked hidden slots and the common combat rule. Recorded play review checked the hand labels and logs. The torso runs finished after the review of the hand results. Keep comparisons tied to the part the game actually hit, even when damage happens to match.
- Private Apple silicon Mac player only. The prior public app remains unchanged. No full regression, Intel run, physical controller or performance benchmark. These labels describe ordinary location-based armor and make no promises about attacks that bypass it.
"""
for f,a in changes.items(): f.write_text(a);files.append(str(f))
out.mkdir()
(out/'README.md').write_text(body)
files.append(str(out/'README.md'))
for source,dest in [('before-cover/view','1-before'),('cover/view','2-left'),('re-cover/field','3-left-hit'),('exposed/view','4-right'),('exposed/report','5-right-hit')]:
 f=out/(dest+'.png');shutil.copyfile(r/(source+'.png'),f);files.append(str(f))
assert len(files)==len(set(files))==19
(r/'all').write_text('\n'.join(files)+'\n')
