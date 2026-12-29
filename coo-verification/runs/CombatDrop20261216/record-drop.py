from pathlib import Path
import shutil, json, subprocess, xml.etree.ElementTree as ET
r=Path(__file__).parent
subprocess.run(['python3',str(r/'outcomes.py')],check=True)
subprocess.run(['python3',str(r/'check-broad.py')],check=True)
stats=ET.parse(r/'direct.xml').getroot()
passed,skipped=int(stats.get('passed')),int(stats.get('skipped'))
save=json.loads((r/'rescue-final-save-compatibility.json').read_text())
folder=Path('Docs/Verification/MachineSystems/CombatDrop20261216')
heading='## December 16 · Where did the dagger land?'
link='[Play record and limits](Verification/MachineSystems/CombatDrop20261216/README.md).'
def shots():
 return [('before-slide/report.png','1-before.png','Before the fix, a displaced scrabbler appeared to put down the dagger. The log reported a successful Disarm.'),
 ('shift/report.png','2-interrupted.png','The same test now reports an interruption. The scrabbler kept its dagger.'),
 ('pickup-handoff/report.png','3-underfoot.png','After Continue, the traveler picks up the dagger that the test moved underfoot.'),
 ('ordinary/report.png','4-ordinary.png','Without an interruption, a single dagger falls at the scrabbler’s feet.'),
 ('pickup-ordinary/pick.png','5-adjacent.png','After Continue the adjacent pickup offers the fallen dagger.')]
for name,_,__ in shots():assert (r/name).is_file(),name
images='\n\n'.join(f'![{caption}]({dst})' for _,dst,caption in shots())
receipt=f"""# Where did the dagger land?

The traveler sees a scrabbler in the next square at Gleaners. Is there a dagger worth spending another turn to pick up, or is the scrabbler still holding it?

The previous action announced a drop even when the target moved out of reach or the dagger had already gone elsewhere. Following the new position could put the item beyond reach. Forcing the original drop could also undo a valid transfer. The game now checks the same contact and item before it commits. A lost contact gives the player another choice immediately. A genuine transfer stands. Only a successful Disarm announces a drop, spends the turn and starts the cooldown.

## What the player saw

{images}

## Matched play

The private Mac player loaded the same learned checkpoint in Gleaners’ yard. As in the previous check, we supplied a cudgel and two skill points and bought the skills through Skills. The traveler at (62,16) had 40 HP and a dagger in the pack. The scrabbler at (63,16) had 9 HP and a different dagger in hand. We used 7, then east, and opened the log. Escape provided the cancellation comparison.

A temporary test listener moved the scrabbler or the dagger during the equipment event. We found no ordinary resident with this exact reaction. These are controlled interruptions using the real action. The listener was removed before saving. In the ordinary comparison the scrabbler stayed put and hit back with a claw for 5 damage.

| During the attempt | Before | After |
| --- | --- | --- |
| The scrabbler moves east | The dagger lands at (64,16) and the skill reports success. | The scrabbler stays at (64,16) with its dagger still equipped. The traveler can aim again after Continue. |
| The dagger moves to the traveler’s feet | The skill takes it back to (63,16). | It stays at (62,16). Continue, then G, picks it up underfoot. |
| Ordinary Disarm | See the earlier ordinary drop comparison in [the Disarm check](../CombatDisarm20261216/README.md). | The dagger lands at (63,16). After Continue, C, east, Take item and Enter collect it. |

Both old interruptions went from tick 497 to 507 with cooldown 49. Both corrected interruptions stayed at 497 with no cooldown and no success event. Escape also kept the initial state. The ordinary drop advanced to 507, started recovery and announced one success. Both pickups spent one turn and merged the item into the existing dagger stack. In the underfoot test, the independent listener put the dagger there. The scrabbler struck for 4 and bleeding cost another 2 HP during pickup. The adjacent pickup exposed the traveler to a 6 HP claw hit. Those rolls can vary. Five fresh Continue checks covered the displaced target, both ground locations and both pickups. Each pickup left two daggers in the pack and none on the ground.

## Verification and limits

- Twelve tests first failed with nine passing controls. A second failing case showed that an item absorbed into another stack could be put back into a hand with zero quantity. That case now leaves two units in the receiving stack and no empty item on the body.
- Native checks cover all 37 hand-equippable melee definitions in the test selection with the player body as the target, both on interruption and on success. Other cases cover a changed owner, either participant moving, a replaced item, changed hands, ground refusal, ordinary drops and correct restoration of the equipment bonus. The private play comparison used one scrabbler, one dagger and keyboard input.
- A wider selection had 3,258 passes, six failures and one opt-in skip. All six failures reproduced at the same assertions on unchanged 9288fa630 and on the new runtime. Two partial salt tests paired a capacity of 3 with 99. They now use matching limits after setup, alongside the existing test that refuses mismatched limits. Four other cases assume an item is still reserved when a split is announced. The announcement runs after commit. Separate unpublished work in that test file was left alone. Those four failures remain open on main.
- The final focused selection, including both salt capacities and excluding the separate split tests, had {passed:,} passes and {skipped} skipped. This is a targeted run. Full regression, other controllers and Intel execution remain separate.
- A separate copy of the traveler’s save retained tick {save['tick']}, HP, zone, position, currency, {len(save['inventory'])} carried entries, worn equipment and tracked temper effects through Continue and re-save. Four original file hashes matched. No save format changed.
- Independent design, source and recorded gameplay reviews found no blocking issue with these cases. The key comparison is whether the next pickup agrees with the log after returning. Check both the real destination and the remaining quantity before restoring an item. The original ID alone can outlive its last unit.
"""
docs={'MACHINE-SYSTEMS-DESIGN':'A drop belongs to the original contact. Equipment changes can move the owner, replace an item or give it to someone else. Keep that independent change. Restore the original binding only when the item is still available and has units left. Report success after placement.',
'MACHINE-SYSTEMS-EXECUTION-PLAN':f'Controlled Gleaners interruptions now keep the target’s equipment or the existing ground transfer and spend no turn. The normal drop still costs a turn. Five outcome reloads and a separate traveler copy matched. Focused selection had {passed:,} passes and {skipped} skipped. Four pre-existing split tests remain open in the wider selection. Only the private player used the test listener.',
'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP':'After a real drop, the traveler can risk another turn to collect the single item. When a test reaction moved it underfoot, G collected it there after Continue. Both pickup paths merged into the existing stack. No machine or route gate changed.'}
audit=Path('Docs/PLAYER-ACTION-AUDIT-PLAN.md')
changes={}
a=audit.read_text()
lo=a.index('Check an interrupted item drop.')
hi=a.index('## December 16 · What did Disarm knock loose?',lo)
assert hi-lo<500
changes[audit]=a[:lo]+f"""Check the Equipment armor rating against a hit on a covered and an uncovered body part. Compare the displayed total, local protection and dodge before changing an item. Preserve combat balance.

{heading}

**Attempt.** Disarm the adjacent scrabbler, then recover its dagger. **Before.** A reaction could move the target or the item. The action still announced a drop and spent a turn. **Change.** Ordinary and forced drops check the original position, item and owner. Only a real disarm starts the cooldown. **Example.** In the controlled test, the dagger redirected underfoot stayed there through Continue. G picked it up. A normal drop required reaching into the adjacent square. Both left exactly two daggers in the pack. **Coverage.** All 37 eligible melee definitions had native success and interruption checks. Private keyboard play used a supplied reaction, five outcome reloads and a separate traveler copy. No ordinary creature with that reaction was found. {link}

"""+a[hi:]
for name,paragraph in docs.items():
 f=Path('Docs/'+name+'.md')
 old=f.read_text()
 assert old.startswith('## December 16 · What did Disarm knock loose?')
 changes[f]=heading+'\n\n'+paragraph+' '+link+'\n\n'+old
assert not folder.exists()
for path in changes:assert not subprocess.check_output(['git','status','--porcelain','--',str(path)])
folder.mkdir()
for src,dst,caption in shots():shutil.copyfile(r/src,folder/dst)
(folder/'README.md').write_text(receipt)
for path,body in changes.items():path.write_text(body)
(r/'all').write_text((r/'owned').read_text().strip()+'\n'+'\n'.join(str(f) for f in [*changes.keys(),*sorted(folder.iterdir())])+'\n')
